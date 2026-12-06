using System;
using System.Collections.Generic;
[Serializable]
public class ProgressData
{
    public int version = 1;
    public string savedAt;
    public Dictionary<string, int> values = new();
}
