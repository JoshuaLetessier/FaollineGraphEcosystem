using Faolline.GraphLocalization.Editor;
using NUnit.Framework;

namespace Faolline.GraphLocalization.Tests
{
    public class AudioPreviewTests
    {
        [Test]
        public void ThisUnityVersion_StillPlaysClipsInTheEditor()
        {
            Assert.IsTrue(AudioPreview.IsAvailable, "UnityEditor.AudioUtil changed: the play buttons are hidden");
            Assert.IsNull(AudioPreview.Playing);
            Assert.DoesNotThrow(() => AudioPreview.Play(null));
            Assert.DoesNotThrow(AudioPreview.Stop);
        }
    }
}
