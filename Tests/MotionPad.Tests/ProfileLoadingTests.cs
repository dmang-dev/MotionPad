using System;
using System.IO;
using System.Linq;
using Xunit;

namespace MotionPad.Tests
{
    /// <summary>
    /// Profiles (.wup) are user files, possibly downloaded. A damaged one must load as a usable
    /// profile instead of crashing the app (on load, or later on every input frame).
    /// </summary>
    public class ProfileLoadingTests
    {
        private static AssignmentProfile Load(string json)
        {
            string file = Path.GetTempFileName();
            try
            {
                File.WriteAllText(file, json);
                Assert.True(App.LoadFromFile(file, out AssignmentProfile profile));
                return profile;
            }
            finally
            {
                File.Delete(file);
            }
        }

        // Does what NintyControl.LoadProfile does with a loaded profile and checks that none of
        // the values it later uses as array indexes are out of range.
        private static void AssertSafeToApply(AssignmentProfile profile)
        {
            var mapping = profile.ToAssignmentArray(null);

            Assert.Equal(4, mapping.Length);
            Assert.NotNull(profile.RumbleDevices);
            Assert.Equal(4, profile.RumbleDevices.Length);

            foreach (var assignment in mapping.SelectMany(m => m.Values).SelectMany(c => c))
            {
                Assert.NotNull(assignment);

                if (assignment is XInputButtonAssignment xButton)
                {
                    Assert.InRange((int)xButton.Device, 1, 4);
                }

                if (assignment is ShiftAssignment shift)
                {
                    Assert.InRange((int)shift.TargetState, 0, ShiftAssignment.SHIFT_STATE_COUNT - 1);
                    Assert.NotNull(shift.ToggleStates);
                    Assert.All(shift.ToggleStates, s => Assert.InRange((int)s, 0, ShiftAssignment.SHIFT_STATE_COUNT - 1));
                    Assert.False(shift.Toggles && shift.ToggleStates.Count == 0);
                }
            }
        }

        [Theory]
        [InlineData("{\"MainAssignments\":[],\"RumbleDevices\":[]}")]
        [InlineData("{\"MainAssignments\":[],\"RumbleDevices\":null}")]
        [InlineData("{\"MainAssignments\":[],\"RumbleDevices\":[true,true,true,true,true,true]}")]
        [InlineData("{\"MainAssignments\":null,\"RedAssignments\":null,\"BlueAssignments\":null,\"GreenAssignments\":null}")]
        [InlineData("{\"MainAssignments\":[{\"input\":\"wA\",\"collection\":[{\"type\":6,\"xinputButtonAssignment\":{\"Button\":0,\"Device\":0}}]}]}")]
        [InlineData("{\"MainAssignments\":[{\"input\":\"wA\",\"collection\":[{\"type\":6,\"xinputButtonAssignment\":{\"Button\":0,\"Device\":5}}]}]}")]
        [InlineData("{\"MainAssignments\":[{\"input\":\"wA\",\"collection\":[{\"type\":4,\"shiftAssignment\":{\"TargetState\":7}}]}]}")]
        [InlineData("{\"MainAssignments\":[{\"input\":\"wA\",\"collection\":[{\"type\":4,\"shiftAssignment\":{\"TargetState\":1,\"Toggles\":true,\"ToggleStates\":null}}]}]}")]
        [InlineData("{\"MainAssignments\":[{\"input\":\"wA\",\"collection\":[{\"type\":4,\"shiftAssignment\":{\"TargetState\":1,\"Toggles\":true,\"ToggleStates\":[1,9]}}]}]}")]
        [InlineData("{\"MainAssignments\":[{\"input\":\"wA\",\"collection\":[]},{\"input\":\"wA\",\"collection\":[]}]}")]
        [InlineData("{\"MainAssignments\":[{\"input\":null,\"collection\":[]}]}")]
        [InlineData("{\"MainAssignments\":[{\"input\":\"wA\",\"collection\":null}]}")]
        [InlineData("{\"MainAssignments\":[{\"input\":\"wA\",\"collection\":[null]}]}")]
        [InlineData("{\"MainAssignments\":[null]}")]
        public void DamagedProfileIsSafeToApply(string json)
        {
            AssertSafeToApply(Load(json));
        }

        [Fact]
        public void ValidProfileIsKeptIntact()
        {
            var profile = Load(
                "{\"MainAssignments\":[" +
                "{\"input\":\"wA\",\"collection\":[{\"type\":6,\"xinputButtonAssignment\":{\"Button\":0,\"Device\":2}}]}," +
                "{\"input\":\"wB\",\"collection\":[{\"type\":4,\"shiftAssignment\":{\"TargetState\":1,\"Toggles\":true,\"ToggleStates\":[0,1]}}]}]," +
                "\"RumbleDevices\":[true,false,true,false]}");

            var mapping = profile.ToAssignmentArray(null);

            var xButton = Assert.Single(mapping[0]["wA"].OfType<XInputButtonAssignment>());
            Assert.Equal(XInputDirector.XInput_Device.Device_B, xButton.Device);

            var shift = Assert.Single(mapping[0]["wB"].OfType<ShiftAssignment>());
            Assert.True(shift.Toggles);
            Assert.Equal(new[] { ShiftState.None, ShiftState.Red }, shift.ToggleStates);

            Assert.Equal(new[] { true, false, true, false }, profile.RumbleDevices);
        }

        [Fact]
        public void DuplicateInputKeepsLastEntry()
        {
            var profile = Load(
                "{\"MainAssignments\":[" +
                "{\"input\":\"wA\",\"collection\":[{\"type\":6,\"xinputButtonAssignment\":{\"Button\":0,\"Device\":1}}]}," +
                "{\"input\":\"wA\",\"collection\":[{\"type\":6,\"xinputButtonAssignment\":{\"Button\":0,\"Device\":3}}]}]}");

            var xButton = Assert.Single(profile.ToAssignmentArray(null)[0]["wA"].OfType<XInputButtonAssignment>());
            Assert.Equal(XInputDirector.XInput_Device.Device_C, xButton.Device);
        }
    }
}
