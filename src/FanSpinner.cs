using Mafi.Core.Factory.Machines;
using Mafi.Unity.Entities;
using UnityEngine;

namespace Geothermal
{
    /// <summary>Turns a fan while the machine it belongs to works. It speeds up and slows down gently.</summary>
    public sealed class FanSpinner : MonoBehaviour
    {
        private const float DEGREES_PER_SECOND = 260;
        private const float SECONDS_TO_FULL_SPEED = 3;

        /// <summary>Game time that passed since the last frame. Zero while the game is paused.</summary>
        internal static float DeltaSeconds;

        private EntityMb m_owner;
        private float m_speed;

        private void Update()
        {
            // The game adds the owner after it has copied the model. Previews while building have none and stand still.
            if (!m_owner)
            {
                m_owner = GetComponentInParent<EntityMb>();
                if (!m_owner) return;
            }
            if (DeltaSeconds <= 0) return;
            bool works = m_owner.Entity is Machine machine && machine.WorkedThisTick;
            m_speed = Mathf.MoveTowards(m_speed, works ? 1 : 0, DeltaSeconds / SECONDS_TO_FULL_SPEED);
            if (m_speed > 0) transform.Rotate(0, m_speed * DEGREES_PER_SECOND * DeltaSeconds, 0, Space.Self);
        }
    }
}
