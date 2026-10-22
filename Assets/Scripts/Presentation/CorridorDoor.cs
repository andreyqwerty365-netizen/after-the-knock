using System;
using UnityEngine;

namespace AfterTheKnock
{
    // Place this on an imported corridor hinge; its leaf rotates before a room opens.
    public sealed class CorridorDoor : MonoBehaviour
    {
        public string RoomId;
        public Transform Hinge;
        public float OpenAngle = -92;
        [NonSerialized] public Quaternion ClosedRotation;
    }
}
