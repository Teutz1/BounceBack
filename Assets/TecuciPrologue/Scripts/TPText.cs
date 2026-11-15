using System.Text;
using UnityEngine;

namespace TecuciPrologue
{
    public static class TPText
    {
        static Font font;
        public const string RomanianGlyphs="ĂÂÎȘȚăâîșț ŞŢşţ · → ↓ • 0123456789";
        public static Font Font
        {
            get
            {
                if(font==null)font=Resources.Load<Font>("TecuciPrologue/Fonts/Inter-Regular");
                if(font==null)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }
        public static string Clean(string value)
        {
            if(string.IsNullOrEmpty(value))return value;
            return value.Replace('ş','ș').Replace('Ş','Ș').Replace('ţ','ț').Replace('Ţ','Ț').Normalize(NormalizationForm.FormC);
        }
    }
}
