using UnityEngine;
using UnityEngine.InputSystem;

public sealed class AssemblyCell : MonoBehaviour
{
    public enum Phase
    {
        Feed, Approach, Grip, Lift, Transfer, Lower, Release, Raise, ParkLoader,
        ApproachScan, Inspect, ParkScanner, Dispatch
    }

    public Transform[] loader, scanner; // Simplified arms in the original greybox.
    public Irb4600 robot, inspector;
    public Transform tray, liftColumn, battery, chassis, leftJaw, rightJaw;
    public Renderer inspectionLight;
    public LineRenderer scanBeam;
    public Material ready, inspected;
    public CellConnection Connection { get; } = new CellConnection();

    static readonly Vector3 Pick = new(5.5f, 1.14f, 9f);
    static readonly Vector3 Seat = new(7, 1.14f, 7);
    static readonly Vector3 Clearance = Vector3.up * .65f;
    static readonly Vector3 LoadHome = Pick + Clearance;
    static readonly Vector3 ScanHome = new(5.5f, 1.68f, 5.5f);
    static readonly Vector3 ScanPoint = new(7, 1.68f, 7);
    static readonly Vector3 Station = new(7, 0, 7);

    Transform GripTip => robot ? robot.tcp : loader[5];
    Transform Lens => inspector ? inspector.tcp : scanner[5];
    Irb4600 Selected => selectInspector ? inspector : robot;
    bool selectInspector, held, released;
    float elapsed;
    Vector3 loadTarget, scanTarget;

    public Phase Current { get; private set; }
    public bool Paused { get; private set; }
    public bool SupplyEnabled { get; private set; } = true;
    public bool Passed { get; private set; }
    public string WaitingFor { get; private set; }
    public bool AtStation => Near(chassis, Station);
    public bool Stock => Near(battery, Pick - Vector3.up * .15f);
    public bool Seated => chassis.gameObject.activeInHierarchy &&
        Near(battery, chassis.TransformPoint(Vector3.up * .99f)) &&
        Quaternion.Angle(battery.rotation, chassis.rotation) < 2;
    public bool LoaderHome => Near(GripTip, LoadHome);
    public bool ScannerHome => Near(Lens, ScanHome);
    public bool Gripped => battery.gameObject.activeInHierarchy &&
        leftJaw.gameObject.activeInHierarchy && rightJaw.gameObject.activeInHierarchy &&
        Near(battery, GripTip.TransformPoint(Vector3.down * .15f)) &&
        Quaternion.Angle(battery.rotation, GripTip.rotation) < 2 &&
        Mathf.Abs(Vector3.Distance(leftJaw.position, rightJaw.position) - .54f) < .003f;

    static bool Near(Transform sensor, Vector3 point) =>
        sensor.gameObject.activeInHierarchy && (sensor.position - point).sqrMagnitude < .005f * .005f;

    void Start() => ResetCycle();
    void OnDisable() => Connection.Stop();

    public void SwitchConnection()
    {
        if (Connection.Enabled) Connection.Stop();
        else if (robot && inspector) Connection.Start(this);
    }

    public void ResetCycle()
    {
        if (robot && robot.Manual) robot.ToggleManual();
        if (inspector && inspector.Manual) inspector.ToggleManual();
        held = released = Passed = false;
        WaitingFor = null;
        Current = Phase.Feed;
        elapsed = 0;
        loadTarget = LoadHome;
        scanTarget = ScanHome;
        Move(robot, loader, loadTarget, float.PositiveInfinity);
        Move(inspector, scanner, scanTarget, float.PositiveInfinity);
        SetTray(0, 0);
        chassis.position = new Vector3(1.7f, 0, 7);
        battery.SetPositionAndRotation(tray.position + Vector3.up * .19f, Quaternion.identity);
        battery.gameObject.SetActive(SupplyEnabled);
        CloseJaws(0);
        inspectionLight.sharedMaterial = ready;
        if (scanBeam) scanBeam.enabled = false;
    }

    public void ToggleSupply()
    {
        SupplyEnabled = !SupplyEnabled;
        if (Current == Phase.Feed) battery.gameObject.SetActive(SupplyEnabled);
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys != null && keys.f8Key.wasPressedThisFrame) SwitchConnection();
        if (Connection.Locked) return;
        if (keys != null)
        {
            if (keys.spaceKey.wasPressedThisFrame) Paused = !Paused;
            if (keys.bKey.wasPressedThisFrame)
            {
                if (Connection.Enabled) Connection.RequestSupply(!SupplyEnabled);
                else ToggleSupply();
                return;
            }
            if (keys.rKey.wasPressedThisFrame)
            {
                if (Connection.Enabled) Connection.RequestSupply(true);
                else if (!SupplyEnabled) ToggleSupply();
                ResetCycle();
                return;
            }
            if (inspector && keys.tabKey.wasPressedThisFrame && !Selected.Manual)
                selectInspector = !selectInspector;
        }
        if (Paused) return;
        if (Selected) Selected.ReadKeys(keys, Time.deltaTime);
        Step(Time.deltaTime);
    }

    // Durations shape motion only. Never advance past an unconfirmed handoff.
    public void Step(float dt)
    {
        if (Paused || Connection.Locked || dt <= 0) return;
        WaitingFor = null;
        Advance(dt);
        if (Current == Phase.Inspect && WaitingFor != null) elapsed = 0;
        if (scanBeam)
        {
            scanBeam.enabled = Current == Phase.Inspect && WaitingFor == null;
            if (scanBeam.enabled)
            {
                float x = Mathf.Lerp(-.30f, .30f, elapsed / .5f);
                scanBeam.SetPosition(1, new Vector3(x, -.532f, -.21f));
                scanBeam.SetPosition(2, new Vector3(x, -.532f, .21f));
            }
        }
    }

    void Advance(float dt)
    {
        if ((robot && robot.Manual) || (inspector && inspector.Manual))
        {
            if (held) FollowGripper();
            WaitingFor = "MANUAL CONTROL";
            return;
        }
        if (Current != Phase.Feed && Current != Phase.Dispatch && !AtStation)
        {
            WaitingFor = "CHASSIS";
            return;
        }
        if (held && !Gripped)
        {
            WaitingFor = "GRIP LOST";
            return;
        }
        if (released && !Seated)
        {
            WaitingFor = "BATTERY SEAT";
            return;
        }

        float next = elapsed + dt;
        float Motion(float duration) => Mathf.SmoothStep(0, 1, next / duration);
        Vector3 Arc(Vector3 from, Vector3 to, Vector3 center, float duration) =>
            center + Vector3.Slerp(from - center, to - center, Motion(duration));

        // Restore the idle arm first after jogging. No shared-zone motion until it is parked.
        bool scanning = Current >= Phase.ApproachScan;
        if (scanning && (!Move(robot, loader, LoadHome, dt) || !LoaderHome))
        {
            WaitingFor = "A01 RETURN";
            return;
        }
        if (!scanning && (!Move(inspector, scanner, ScanHome, dt) || !ScannerHome))
        {
            WaitingFor = "A02 RETURN";
            return;
        }

        bool done;
        switch (Current)
        {
            case Phase.Feed:
                SetTray(Motion(2.4f), Mathf.SmoothStep(0, 1, (next - 2.4f) / 1.2f));
                chassis.position = Vector3.Lerp(new Vector3(1.7f, 0, 7), Station, Motion(3));
                done = next >= 3.6f && AtStation && Stock && LoaderHome && ScannerHome;
                if (next >= 3.6f && !done)
                    WaitingFor = !Stock ? "BATTERY SUPPLY" : !AtStation ? "CHASSIS" : "ARM HOME";
                break;
            case Phase.Approach:
                if (!Stock) { WaitingFor = "BATTERY SUPPLY"; return; }
                loadTarget = Vector3.Lerp(LoadHome, Pick, Motion(.7f));
                done = next >= .7f;
                break;
            case Phase.Grip:
                CloseJaws(Motion(.4f));
                done = next >= .4f && Stock && Gripped;
                if (next >= .4f && !done) WaitingFor = "GRIP CONFIRM";
                break;
            case Phase.Lift:
                loadTarget = Vector3.Lerp(Pick, LoadHome, Motion(.8f));
                done = next >= .8f;
                break;
            case Phase.Transfer:
                loadTarget = Arc(LoadHome, Seat + Clearance, new Vector3(7, LoadHome.y, 8.5f), 1.8f);
                done = next >= 1.8f;
                break;
            case Phase.Lower:
                loadTarget = Vector3.Lerp(Seat + Clearance, Seat, Motion(.7f));
                done = next >= .7f;
                break;
            case Phase.Release:
                if (!Seated) { WaitingFor = "BATTERY SEAT"; return; }
                CloseJaws(1 - Motion(.4f));
                done = next >= .4f;
                break;
            case Phase.Raise:
                loadTarget = Vector3.Lerp(Seat, Seat + Clearance, Motion(.6f));
                done = next >= .6f;
                break;
            case Phase.ParkLoader:
                loadTarget = Arc(Seat + Clearance, LoadHome, new Vector3(7, LoadHome.y, 8.5f), 1.5f);
                SetTray(1, 1 - Motion(1.5f));
                done = next >= 1.5f;
                break;
            case Phase.ApproachScan:
            case Phase.ParkScanner:
                bool entering = Current == Phase.ApproachScan;
                scanTarget = Arc(entering ? ScanHome : ScanPoint, entering ? ScanPoint : ScanHome,
                    new Vector3(7, ScanHome.y, 5.5f), .8f);
                done = next >= .8f;
                break;
            case Phase.Inspect:
                // Require uninterrupted alignment and standoff for the exposure.
                if (!Near(Lens, ScanPoint) || !Near(battery, Lens.TransformPoint(Vector3.down * .69f)))
                {
                    WaitingFor = "LENS ALIGNMENT";
                    Move(inspector, scanner, scanTarget, dt);
                    return;
                }
                done = next >= .5f;
                break;
            case Phase.Dispatch:
                if (!Passed || !ScannerHome)
                {
                    WaitingFor = "A02 RETURN";
                    Move(inspector, scanner, ScanHome, dt);
                    return;
                }
                SetTray(1 - Motion(3), 0);
                Vector3 previous = chassis.position;
                chassis.position = Station + Vector3.right * (8 * Motion(3.4f));
                battery.position += chassis.position - previous;
                done = next >= 3.4f;
                break;
            default: return;
        }

        bool reached = scanning ? Move(inspector, scanner, scanTarget, dt)
                                : Move(robot, loader, loadTarget, dt);
        if (held) FollowGripper();
        if (!reached) { WaitingFor = "ROBOT POSITION"; return; }
        elapsed = next;
        if (!done) return;
        if (Current == Phase.Grip) held = true;
        if (Current == Phase.Lower)
        {
            if (!Seated) { WaitingFor = "BATTERY SEAT"; return; }
            held = false;
            released = true;
        }
        if (Current == Phase.Inspect)
        {
            Passed = true;
            inspectionLight.sharedMaterial = inspected;
        }
        if (Current == Phase.Dispatch) { ResetCycle(); return; }
        Current++;
        elapsed = 0;
    }

    static bool Move(Irb4600 arm, Transform[] simple, Vector3 point, float dt)
    {
        if (arm) return arm.Drive(point, dt);
        Solve(simple, point);
        return true;
    }

    void SetTray(float feed, float lift)
    {
        var previous = tray.position;
        tray.position = new Vector3(5.5f, .16f + .64f * lift, 4.3f + 4.7f * feed);
        liftColumn.localScale = new Vector3(.28f, .01f + .64f * lift, .28f);
        liftColumn.localPosition = Vector3.down * (.04f + liftColumn.localScale.y * .5f);
        if (Current == Phase.Feed) battery.position += tray.position - previous;
    }

    void CloseJaws(float closed)
    {
        leftJaw.localPosition = new Vector3(0, -.10f, -.38f + .11f * closed);
        rightJaw.localPosition = new Vector3(0, -.10f, .38f - .11f * closed);
    }

    void FollowGripper() => battery.SetPositionAndRotation(
        GripTip.TransformPoint(Vector3.down * .15f), GripTip.rotation);

    void OnGUI()
    {
        if (!Selected || Event.current.type != EventType.Repaint) return;
        string state = Paused ? "PAUSED" : WaitingFor != null ? "WAIT  /  " + WaitingFor : Current.ToString();
        string sensors = $"Supply {(SupplyEnabled ? "ON" : "OFF")}    Grip {(Gripped ? "YES" : "-")}    Seat {(Seated ? "YES" : "-")}    " +
            $"A01 {(LoaderHome ? "HOME" : "BUSY")}    A02 {(ScannerHome ? "HOME" : "BUSY")}    QC {(Passed ? "PASS" : "-")}";
        if (Connection.Locked) state = "WAIT  /  " + Connection.Status;
        Selected.DrawPanel(selectInspector ? "A02" : "A01", state, sensors,
            Paused || WaitingFor != null || Connection.Locked, Connection.Status);
    }

    // Two equal links, elbow up. Counter-rotate the wrist to keep the tool level.
    static void Solve(Transform[] joints, Vector3 tip)
    {
        const float link = 1.1f;
        Vector3 v = tip + Vector3.up * .42f - joints[0].position;
        float yaw = -Mathf.Atan2(v.z, v.x) * Mathf.Rad2Deg;
        float elevation = Mathf.Asin(v.y / v.magnitude) * Mathf.Rad2Deg;
        float bend = Mathf.Acos(Mathf.Clamp01(v.magnitude / (2 * link))) * Mathf.Rad2Deg;
        joints[0].localRotation = Quaternion.Euler(0, yaw, 0);
        joints[1].localRotation = Quaternion.Euler(0, 0, elevation + bend);
        joints[2].localRotation = Quaternion.Euler(0, 0, -2 * bend);
        joints[3].localRotation = Quaternion.Euler(0, 0, bend - elevation);
        joints[4].localRotation = Quaternion.Euler(0, -yaw, 0);
    }
}
