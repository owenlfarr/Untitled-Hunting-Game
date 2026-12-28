#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace Ridge.Editor
{
    // OpenXR 1.14 adds these whenever the Pro is in the device list.
    // This game only uses the headset and controllers.
    public sealed class QuestManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 9999;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            const string android = "http://schemas.android.com/apk/res/android";
            foreach (var file in Directory.GetFiles(path, "AndroidManifest.xml", SearchOption.AllDirectories))
            {
                var doc = new XmlDocument();
                doc.Load(file);
                bool dirty = false;
                foreach (XmlElement entry in doc.SelectNodes("/manifest/uses-feature|/manifest/uses-permission"))
                {
                    string name = entry.GetAttribute("name",android);
                    if (name != "oculus.software.eye_tracking" && name != "com.oculus.permission.EYE_TRACKING") continue;
                    entry.ParentNode.RemoveChild(entry);
                    dirty = true;
                }
                // OpenXR 1.14 includes the original Quest and uses two legacy device aliases.
                foreach (XmlElement meta in doc.SelectNodes("/manifest/application/meta-data"))
                {
                    if (meta.GetAttribute("name", android) != "com.oculus.supportedDevices") continue;
                    meta.SetAttribute("value", android, "quest2|questpro|quest3|quest3s");
                    dirty = true;
                }
                if (dirty) doc.Save(file);
            }
        }
    }
}
#endif
