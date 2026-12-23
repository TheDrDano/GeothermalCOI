using System;
using Mafi;
using Mafi.Core;
using Mafi.Core.Map;
using Mafi.Core.Products;
using Mafi.Core.Terrain.Generation;
using Mafi.Serialization;

namespace Geothermal
{
    /// <summary>
    /// An underground heat deposit. The game treats it like groundwater, which gives it the resource overlay, the
    /// placement check and the reserve gauge. All wells on a spot share its heat, and the ground reheats all the time. So a
    /// spot can feed a few wells forever, and more wells than that only share the same steam. Hidden until surveyed.
    /// Integer math only, this runs in the deterministic simulation.
    /// </summary>
    public sealed class HotSpot : IVirtualTerrainResource
    {
        /// <summary>Wells make full steam down to this share of the capacity, and less and less below it.</summary>
        public const int FULL_OUTPUT_PERCENT = 50;

        /// <summary>
        /// Steam a spot gives forever, per month: 160 for the smallest and 256 for the biggest one. That is always less than the
        /// 288 of the first nuclear reactor, however many plants share the spot.
        /// </summary>
        private const int REHEAT = 40;
        private const int REHEAT_PER_RADIUS = 6;
        private const int DAYS_PER_MONTH = 30;

        /// <summary>How far a rig finds spots, to their rim, and how long that takes: a month plus 0.7 days per tile.</summary>
        public const int SURVEY_REACH = 300;
        private const int SURVEY_MIN_DAYS = 30;
        private const int SURVEY_DAYS_PER_10_TILES = 7;

        /// <summary>Added to the peak in saves since 0.3, to tell them from older ones.</summary>
        private const int FORMAT_MARK = 1000;

        /// <summary>Output at the rim, relative to the center.</summary>
        private const int RIM_PERCENT = 60;

        private static readonly Action<object, BlobWriter> s_serialize = (o, w) => ((HotSpot)o).serializeData(w);
        private static readonly Action<object, BlobReader> s_deserialize = (o, r) => ((HotSpot)o).deserializeData(r);

        /// <summary>Output at the center, in percent of the recipe.</summary>
        public int PeakPercent { get; private set; }
        public bool IsDiscovered { get; private set; }
        /// <summary>Loaded from a save made before 0.3, where every spot was visible.</summary>
        public bool IsFromOldSave { get; private set; }

        private int m_surveyedDays;
        private int m_recoveryRemainder;

        /// <summary>Not saved, set again on every load.</summary>
        internal WaterSupply Water { get; set; }

        public VirtualResourceProductProto Product { get; private set; }
        public Tile3i Position { get; private set; }
        public RelTile1i MaxRadius { get; private set; }
        public Quantity Capacity { get; private set; }
        public Quantity Quantity { get; private set; }

        public Quantity ConfiguredCapacity => Capacity;
        public PartialQuantity EmergencyQuantity { get; set; }
        public string Name => Product.Id.Value;
        public int Priority => 1;
        public ColorRgba ResourceColor => Product.Graphics.ResourcesVizColor;

        public HotSpot(VirtualResourceProductProto product, Tile3i position, int radius, int peakPercent)
        {
            Product = product;
            Position = position;
            MaxRadius = new RelTile1i(radius);
            PeakPercent = peakPercent;
            Capacity = capacityFor(radius);
            Quantity = Capacity;
        }

        /// <summary>A reserve, so a spot can feed more wells than it can sustain for a year or two.</summary>
        private static Quantity capacityFor(int radius) => new Quantity(radius * radius * 18);

        public void Initialize(IslandMap map, bool isEditorPreview = false) { }

        /// <summary>The game places wells by this, so an unknown spot can't be built on.</summary>
        public bool IsAt(Tile2i position) => IsDiscovered && Covers(position);

        public bool Covers(Tile2i position) => position.DistanceSqrTo(Position.Tile2i) <= MaxRadius.Squared;

        /// <summary>What a well here yields when the spot is fully heated, in percent of the recipe.</summary>
        public int HeatPercentAt(Tile2i position)
        {
            long r2 = MaxRadius.Squared;
            long d2 = position.DistanceSqrTo(Position.Tile2i);
            if (d2 > r2) return 0;
            return (int)(PeakPercent * (RIM_PERCENT * r2 + (100 - RIM_PERCENT) * (r2 - d2)) / (100 * r2));
        }

        /// <summary>How fast a plant here works, in percent: by its place on the spot, and by how much heat is left.</summary>
        public int SpeedPercentAt(Tile2i position)
        {
            long scale = 100L * Capacity.Value;
            long warmth = Math.Min(scale, Quantity.Value * 10000L / FULL_OUTPUT_PERCENT);
            return (int)Math.Max(1, (HeatPercentAt(position) * warmth + scale / 2) / scale);
        }

        /// <summary>Height of the overlay bars: taller is hotter, and they sink as the spot cools.</summary>
        public ThicknessTilesF GetApproxThicknessAt(Tile2i position) => !IsDiscovered
            ? ThicknessTilesF.Zero
            : Product.Graphics.ResourceBarsMaxHeight
                .ScaledBy(Percent.FromPercentVal(HeatPercentAt(position)))
                .ScaledBy(Percent.FromRatio(Quantity.Value, Capacity.Value));

        public ProductQuantity MineResourceAt(Tile2i position, Quantity maxQuantity)
        {
            if (maxQuantity.IsNotPositive) return Product.Product.WithQuantity(Quantity.Zero);
            // A plant pumps down as much water as it wants to get back as steam. Without it no heat comes up.
            if (Water != null && !Water.Has(position, maxQuantity)) return Product.Product.WithQuantity(Quantity.Zero);

            // Weak ground makes plants slower instead of their batches smaller, so their recipe shows what they really make.
            Water?.SetSpeed(position, SpeedPercentAt(position));
            int yield = Math.Min(maxQuantity.Value, Quantity.Value);
            Quantity -= new Quantity(yield);
            // Less than a batch only when the spot is all but empty. The rest of the water stays in the plant.
            Water?.Use(position, new Quantity(yield));
            return Product.Product.WithQuantity(new Quantity(yield));
        }

        public void AddAsMuchAs(Quantity quantity) => Quantity = Capacity.Min(Quantity + quantity);

        public void OnNewDay()
        {
            m_recoveryRemainder += REHEAT + MaxRadius.Value * REHEAT_PER_RADIUS;
            AddAsMuchAs(new Quantity(m_recoveryRemainder / DAYS_PER_MONTH));
            m_recoveryRemainder %= DAYS_PER_MONTH;
        }

        public void Discover() => IsDiscovered = true;

        /// <summary>One day of drilling by a rig. Returns true if it has just found this spot.</summary>
        public bool SurveyFrom(Tile2i rig)
        {
            if (IsDiscovered) return false;
            long reach = SURVEY_REACH + MaxRadius.Value;
            long d2 = rig.DistanceSqrTo(Position.Tile2i);
            if (d2 > reach * reach) return false;

            m_surveyedDays++;
            // Same as comparing the distance to the days, without a square root.
            long searched = MaxRadius.Value + Math.Max(0, m_surveyedDays - SURVEY_MIN_DAYS) * 10L / SURVEY_DAYS_PER_10_TILES;
            if (m_surveyedDays < SURVEY_MIN_DAYS || d2 > searched * searched) return false;
            return IsDiscovered = true;
        }

        // The game finds these two by name. Reading must follow the order of writing.
        public static void Serialize(HotSpot value, BlobWriter writer)
        {
            if (writer.TryStartClassSerialization(value)) writer.EnqueueDataSerialization(value, s_serialize);
        }

        public static HotSpot Deserialize(BlobReader reader)
        {
            if (reader.TryStartClassDeserialization(out HotSpot obj, (Func<BlobReader, Type, HotSpot>)null))
                reader.EnqueueDataDeserialization(obj, s_deserialize);
            return obj;
        }

        private void serializeData(BlobWriter writer)
        {
            writer.WriteGeneric(Product);
            Tile3i.Serialize(Position, writer);
            RelTile1i.Serialize(MaxRadius, writer);
            Quantity.Serialize(Capacity, writer);
            Quantity.Serialize(Quantity, writer);
            writer.WriteInt(PeakPercent + FORMAT_MARK);
            writer.WriteBool(IsDiscovered);
            writer.WriteInt(m_surveyedDays);
            writer.WriteInt(m_recoveryRemainder);
            // Was a rounding remainder before 0.6.1.
            writer.WriteInt(0);
        }

        private void deserializeData(BlobReader reader)
        {
            Product = reader.ReadGenericAs<VirtualResourceProductProto>();
            Position = Tile3i.Deserialize(reader);
            MaxRadius = RelTile1i.Deserialize(reader);
            Capacity = Quantity.Deserialize(reader);
            Quantity = Quantity.Deserialize(reader);
            PeakPercent = reader.ReadInt();
            // These two were about resting before 0.3.
            IsDiscovered = reader.ReadBool();
            m_surveyedDays = reader.ReadInt();
            m_recoveryRemainder = reader.ReadInt();
            reader.ReadInt();

            if (PeakPercent >= FORMAT_MARK) PeakPercent -= FORMAT_MARK;
            else
            {
                IsFromOldSave = true;
                IsDiscovered = false;
                m_surveyedDays = m_recoveryRemainder = 0;
            }

            // Saves from before a balance change. Keeps how full the spot is.
            Quantity capacity = capacityFor(MaxRadius.Value);
            if (Capacity == capacity) return;
            Quantity = new Quantity((int)((long)Quantity.Value * capacity.Value / Math.Max(1, Capacity.Value)));
            Capacity = capacity;
        }
    }
}
