using UnityEngine;

namespace TecuciPrologue
{
    // Printed content stays editable without rebuilding the rest of the scene.
    public sealed class TPNotice : MonoBehaviour
    {
        public string heading;
        [TextArea(3,10)] public string body;
        public string footer;
        public Vector2 pageSize=new Vector2(.87f,1.22f);
    }
}
