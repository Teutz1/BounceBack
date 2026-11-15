using UnityEngine;
using UnityEngine.UI;

namespace TecuciPrologue
{
    public sealed class TPClerk : MonoBehaviour
    {
        public Transform head, leftArm, rightArm;
        public int mode; // 0 typing, 1 looking at player, 2 signing, 3 shouting
        Quaternion headRest, leftRest, rightRest;
        void Start()
        {
            if (head != null) headRest = head.localRotation;
            if (leftArm != null) leftRest = leftArm.localRotation;
            if (rightArm != null) rightRest = rightArm.localRotation;
        }
        void LateUpdate()
        {
            float t = Time.time;
            if (head != null) head.localRotation = headRest * Quaternion.Euler(mode == 0 || mode == 2 ? 22 : -4, Mathf.Sin(t * .8f) * 3, 0);
            if (leftArm != null) leftArm.localRotation = leftRest * Quaternion.Euler(-55 + Mathf.Sin(t * 8) * (mode == 0 ? 6 : 0), 0, -14);
            if (rightArm != null) rightArm.localRotation = rightRest * Quaternion.Euler(-55 + Mathf.Sin(t * (mode == 2 ? 15 : 9)) * (mode == 1 ? 0 : 7), mode == 2 ? Mathf.Sin(t * 13) * 9 : 0, 14);
        }
    }
}
