using System;

// Shared with FactoryServer. JsonUtility serializes public fields.
[Serializable]
public sealed class CellFrame
{
    public string cellId = "A01-A02";
    public string phase = "";
    public string waitingFor = "";
    public bool paused, manual, chassis, stock, grip, seated, loaderHome, scannerHome, passed;
    public float[] a01 = new float[6], a02 = new float[6]; // J1–J6, degrees

    // Empty commandId means observation only. A retry repeats the desired state.
    public string commandId = "";
    public bool supply;
}

[Serializable]
public sealed class FeederState
{
    public long sequence, utcMs;
    public string commandId = "";
    public bool accepted, supply;
}
