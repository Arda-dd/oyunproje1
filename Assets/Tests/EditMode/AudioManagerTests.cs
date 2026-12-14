using Game.Audio;
using NUnit.Framework;

namespace Game.Tests
{
    public class AudioManagerTests
    {
        [TestCase("pickup_1", SoundId.Pickup)]
        [TestCase("pickup_12", SoundId.Pickup)]
        [TestCase("round_end_2", SoundId.RoundEnd)]
        [TestCase("chop", SoundId.Chop)]
        public void TryParseId_MapsFileNamesToIds(string clipName, SoundId expected)
        {
            Assert.IsTrue(AudioManager.TryParseId(clipName, out SoundId id));
            Assert.AreEqual(expected, id);
        }

        [Test]
        public void TryParseId_RejectsUnknownNames()
        {
            Assert.IsFalse(AudioManager.TryParseId("footstep_1", out _));
        }
    }
}
