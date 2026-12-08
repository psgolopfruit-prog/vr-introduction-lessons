using System;
using UnityEngine;

namespace EdoMuseum
{
    public sealed class MuseumMarker : MonoBehaviour
    {
        internal int ExhibitIndex = -1;
        internal string Hint;
        internal Action Activate;
    }
}
