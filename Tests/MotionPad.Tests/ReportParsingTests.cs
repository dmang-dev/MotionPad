using System;
using System.Collections.Generic;
using System.Linq;
using NintrollerLib;
using Xunit;

namespace MotionPad.Tests
{
    /// <summary>
    /// Input reports come from a Bluetooth device, so they must never throw while being parsed:
    /// an exception on the reading thread used to terminate the whole app.
    /// </summary>
    public class ReportParsingTests
    {
        // Every data report type (0x30-0x37 and 0x3D).
        private static readonly byte[] DataReports = { 0x30, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x3D };

        public static IEnumerable<object[]> ControllerTypes()
        {
            return typeof(INintrollerState).Assembly.GetTypes()
                .Where(t => typeof(INintrollerState).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                            && (t.IsValueType || t.GetConstructor(Type.EmptyTypes) != null))
                .OrderBy(t => t.Name)
                .Select(t => new object[] { t });
        }

        [Theory]
        [MemberData(nameof(ControllerTypes))]
        public void ParsingRandomReportsNeverThrows(Type controllerType)
        {
            var rng = new Random(1234);

            foreach (var reportType in DataReports)
            {
                for (int i = 0; i < 200; i++)
                {
                    var data = new byte[22]; // Constants.REPORT_LENGTH (internal)
                    rng.NextBytes(data);
                    data[0] = reportType;

                    var state = (INintrollerState)Activator.CreateInstance(controllerType);
                    var ex = Record.Exception(() => state.Update(data));

                    Assert.True(ex == null, $"{controllerType.Name}, report 0x{reportType:X2}: {ex}");
                }
            }
        }
    }
}
