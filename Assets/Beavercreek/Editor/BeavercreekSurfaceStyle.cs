using System;
using System.Collections.Generic;
using UnityEngine;

// A saved look for the course surfaces: for each surface type, which render material and which
// vertex-paint channel to use (OPCD MAHS materials hold four looks, picked by Red / Green / Blue / unpainted).
// Physics materials are not part of a style; they always follow the surface type.
// Edit and apply with Tools > Beavercreek > Surface Styles.
public class BeavercreekSurfaceStyle : ScriptableObject
{
    public enum Channel { Red, Green, Blue, Unpainted }

    [Serializable]
    public class Entry
    {
        public string surface;      // FAIRWAY, COLLAR, GREEN, TEE, SEMIROUGH, ROUGH, DEEPROUGH, OBGROUND, BUNKER, CARTPATH
        public Material material;
        public Channel channel;
    }

    [TextArea] public string notes;
    public List<Entry> entries = new List<Entry>();

    public Entry Find(string surface)
    {
        foreach (var e in entries) if (e.surface == surface) return e;
        return null;
    }

    public static Color Paint(Channel c)
    {
        switch (c)
        {
            case Channel.Red: return new Color(1, 0, 0, 1);
            case Channel.Green: return new Color(0, 1, 0, 1);
            case Channel.Blue: return new Color(0, 0, 1, 1);
            default: return new Color(0, 0, 0, 1);
        }
    }
}
