using System.Collections;
using UnityEngine;

namespace TecuciPrologue
{
    public enum TPAction { Paper, ApartmentDoor, BuildingDoor, HallDoor, Clerk, Map, ReadNotice, AlarmClock, BackroomsDocument, BackroomsExit }

    public sealed class TPInteractable : MonoBehaviour
    {
        public TPAction action;
        public string prompt;
        public Transform hinge;
        public float openingAngle = 95;
        public bool opened;
        public IEnumerator Open()
        {
            if (opened || hinge == null) yield break;
            opened = true;
            Quaternion from = hinge.localRotation;
            Quaternion to = from * Quaternion.Euler(0, openingAngle, 0);
            float elapsed = 0;
            while (elapsed < .85f)
            {
                elapsed += Time.deltaTime;
                hinge.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, elapsed / .85f));
                yield return null;
            }
        }
        public void ResetDoor()
        {
            if (!opened || hinge == null) return;
            hinge.localRotation *= Quaternion.Euler(0, -openingAngle, 0);
            opened = false;
        }
    }
}
