using System.Collections.Generic;

namespace MotionPad
{
    public class AssignmentProfile
    {
        public List<AssignmentPair> MainAssignments;
        public List<AssignmentPair> RedAssignments;
        public List<AssignmentPair> BlueAssignments;
        public List<AssignmentPair> GreenAssignments;
        public AssignmentProfile SubProfile;
        public string SubName;
        public bool[] RumbleDevices = new bool[4];

        public AssignmentProfile()
        {
            MainAssignments = new List<AssignmentPair>();
            RedAssignments = new List<AssignmentPair>();
            BlueAssignments = new List<AssignmentPair>();
            GreenAssignments = new List<AssignmentPair>();
        }

        public AssignmentProfile(Dictionary<string, AssignmentCollection>[] assignments) : this()
        {
            FromAssignmentArray(assignments);
        }

        public Dictionary<string, AssignmentCollection>[] ToAssignmentArray(IDeviceControl device = null)
        {
            Dictionary<string, AssignmentCollection>[] result = new[] {
                new Dictionary<string, AssignmentCollection>(),
                new Dictionary<string, AssignmentCollection>(),
                new Dictionary<string, AssignmentCollection>(),
                new Dictionary<string, AssignmentCollection>()
            };

            AddAssignments(result[0], MainAssignments, device);
            AddAssignments(result[1], RedAssignments, device);
            AddAssignments(result[2], BlueAssignments, device);
            AddAssignments(result[3], GreenAssignments, device);

            return result;
        }

        public void FromAssignmentArray(Dictionary<string, AssignmentCollection>[] assignments)
        {
            if (assignments.Length > 0)
            {
                foreach (var a in assignments[0])
                    MainAssignments.Add(new AssignmentPair(a.Key, a.Value));
            }

            if (assignments.Length > 1)
            {
                foreach (var a in assignments[1])
                    RedAssignments.Add(new AssignmentPair(a.Key, a.Value));
            }

            if (assignments.Length > 2)
            {
                foreach (var a in assignments[2])
                    BlueAssignments.Add(new AssignmentPair(a.Key, a.Value));
            }

            if (assignments.Length > 3)
            {
                foreach (var a in assignments[3])
                    GreenAssignments.Add(new AssignmentPair(a.Key, a.Value));
            }
        }

        /// <summary>
        /// Repairs a profile read from a file so that it cannot crash the app: profiles are user
        /// files (possibly downloaded), and their values are used directly as array indexes.
        /// Missing lists become empty, the rumble settings get exactly 4 entries, and
        /// assignments with out-of-range values are dropped by <see cref="AddAssignments"/>.
        /// </summary>
        public void Sanitize()
        {
            MainAssignments ??= new List<AssignmentPair>();
            RedAssignments ??= new List<AssignmentPair>();
            BlueAssignments ??= new List<AssignmentPair>();
            GreenAssignments ??= new List<AssignmentPair>();

            var rumble = new bool[4];
            if (RumbleDevices != null)
            {
                for (int i = 0; i < rumble.Length && i < RumbleDevices.Length; i++)
                    rumble[i] = RumbleDevices[i];
            }
            RumbleDevices = rumble;

            SubProfile?.Sanitize();
        }

        private static bool IsValidShiftState(ShiftState state)
        {
            return (int)state >= 0 && (int)state < ShiftAssignment.SHIFT_STATE_COUNT;
        }

        // False for assignments whose values would index outside the virtual controller or
        // shift state arrays; such entries can only come from a damaged or hand-edited file.
        private static bool IsUsable(IAssignment assignment)
        {
            switch (assignment)
            {
                case null:
                    return false;

                case XInputButtonAssignment xButton:
                    return (int)xButton.Device >= (int)XInputDirector.XInput_Device.Device_A
                        && (int)xButton.Device <= (int)XInputDirector.XInput_Device.Device_D;

                case ShiftAssignment shift:
                    if (!IsValidShiftState(shift.TargetState)) return false;
                    shift.ToggleStates = (shift.ToggleStates ?? new List<ShiftState>()).FindAll(IsValidShiftState);
                    if (shift.Toggles && shift.ToggleStates.Count == 0) shift.Toggles = false;
                    return true;

                default:
                    return true;
            }
        }

        private void AddAssignments(Dictionary<string, AssignmentCollection> mapping, List<AssignmentPair> assignmentPairs, IDeviceControl device = null)
        {
            if (assignmentPairs == null) return;

            foreach (var pair in assignmentPairs)
            {
                if (pair == null || string.IsNullOrEmpty(pair.input) || pair.collection == null) continue;

                var collection = new AssignmentCollection();

                foreach (var assignment in pair.GetCollection())
                {
                    if (!IsUsable(assignment)) continue;

                    if (assignment is ShiftAssignment)
                    {
                        (assignment as ShiftAssignment).SetControl(device);
                    }
                    else if (assignment is RumbleAssignment rAssignment && device != null)
                    {
                        rAssignment.SetCallback(device.AddRumble);
                    }

                    collection.Add(assignment);
                }

                // An input listed twice keeps its last entry (Add would throw).
                mapping[pair.input] = collection;
            }
        }
    }

    public class AssignmentPair
    {
        public string input;
        public List<AssignmentInfo> collection;

        public AssignmentPair()
        {
            input = "";
            collection = new List<AssignmentInfo>();
        }

        public AssignmentPair(string inputName, AssignmentCollection assignments) : this()
        {
            input = inputName;

            foreach (var a in assignments)
            {
                AssignmentInfo info = new AssignmentInfo();

                switch (a)
                {
                    case KeyboardAssignment _:
                        info.type = AssignmentType.Keyboard;
                        info.keyboardAssignment = (KeyboardAssignment)a;
                        break;
                    case MouseAssignment _:
                        info.type = AssignmentType.Mouse;
                        info.mouseAssignment = (MouseAssignment)a;
                        break;
                    case MouseButtonAssignment _:
                        info.type = AssignmentType.MouseButton;
                        info.mouseButtonAssignment = (MouseButtonAssignment)a;
                        break;
                    case MouseScrollAssignment _:
                        info.type = AssignmentType.MouseScroll;
                        info.mouseScrollAssignment = (MouseScrollAssignment)a;
                        break;
                    case ShiftAssignment _:
                        info.type = AssignmentType.Shift;
                        info.shiftAssignment = (ShiftAssignment)a;
                        break;
                    case XInputAxisAssignment _:
                        info.type = AssignmentType.XboxAxis;
                        info.xinputAxisAssignment = (XInputAxisAssignment)a;
                        break;
                    case XInputButtonAssignment _:
                        info.type = AssignmentType.XboxButton;
                        info.xinputButtonAssignment = (XInputButtonAssignment)a;
                        break;
                    case RumbleAssignment _:
                        info.type = AssignmentType.Rumble;
                        info.rumbleAssignment = (RumbleAssignment)a;
                        break;
                    default:
                        info.type = AssignmentType.Undefined;
                        break;
                }

                collection.Add(info);
            }
        }

        public AssignmentCollection GetCollection()
        {
            AssignmentCollection result = new AssignmentCollection();

            foreach (var c in collection)
            {
                if (c == null) continue;

                switch (c.type)
                {
                    case AssignmentType.Keyboard:    result.Add(c.keyboardAssignment); break;
                    case AssignmentType.Mouse:       result.Add(c.mouseAssignment); break;
                    case AssignmentType.MouseButton: result.Add(c.mouseButtonAssignment); break;
                    case AssignmentType.MouseScroll: result.Add(c.mouseScrollAssignment); break;
                    case AssignmentType.Shift:       result.Add(c.shiftAssignment); break;
                    case AssignmentType.XboxAxis:    result.Add(c.xinputAxisAssignment); break;
                    case AssignmentType.XboxButton:  result.Add(c.xinputButtonAssignment); break;
                    case AssignmentType.Rumble:      result.Add(c.rumbleAssignment); break;
                }
            }

            return result;
        }
    }

    public class AssignmentInfo
    {
        public AssignmentType type;
        public KeyboardAssignment keyboardAssignment;
        public MouseAssignment mouseAssignment;
        public MouseButtonAssignment mouseButtonAssignment;
        public MouseScrollAssignment mouseScrollAssignment;
        public ShiftAssignment shiftAssignment;
        public XInputAxisAssignment xinputAxisAssignment;
        public XInputButtonAssignment xinputButtonAssignment;
        public RumbleAssignment rumbleAssignment;
    }

    public enum AssignmentType
    {
        Undefined = -1,
        Keyboard,
        Mouse,
        MouseButton,
        MouseScroll,
        Shift,
        XboxAxis,
        XboxButton,
        // 7-9 were vJoy assignments (support removed); the numbers stay reserved so saved profiles keep their meaning.
        // Such entries are skipped when a profile is loaded.
        Rumble = 10
    }
}
