using System.Collections.Generic;

public class GKD
{
    // Root myDeserializedClass = JsonConvert.DeserializeObject<Root>(myJsonResponse);

    [System.Serializable]
    public class Coord
    {
        public float x;
        public float y;
        public float z;
    }

    [System.Serializable]
    public class Hole
    {
        public bool Enabled;
        public int HoleNumber;
        public int Par;
        public int Index;
        public List<Tee> Tees;
        public List<Pin> Pins;
    }

    [System.Serializable]
    public class Pin
    {
        public string Day;
        public Coord Position;
    }

    [System.Serializable]
    public class POOB
    {
        public int pointCount;
        public List<Coord> coords;
    }

    [System.Serializable]
    public class Position
    {
        public double x;
        public double y;
        public double z;
    }

    [System.Serializable]
    public class Root
    {
        public string CourseName;
        public string Homage;
        public string Designer;
        public string CourseImageFileName;
        public string ObjectTextureFileName;
        public string DescriptionTxtFileName;
        public bool design;
        public int region;
        public int terrainMaterial;
        public int hazardCount;
        public double altitude;
        public double slope;
        public int par;
        public int teeTypeCount;
        public Coord RangeAim;
        public Coord RangeTee;
        public POOB pOOB;
        public List<Hole> Holes;
        public List<Hazard> Hazards;
        public List<TeeTypeTotalDistance> TeeTypeTotalDistance;

        [System.Serializable]
        public class Hazard
        {
            public int pointCount;
            public List<Coord> coords;
            public DZpos DZpos;
            public bool freeDrop;
            public bool innerOOB;
            public bool noAIL;
            public bool hasDZ;
        }
 
        [System.Serializable]
        public class DZpos
        {
            public double x;
            public double y;
            public double z;
        }
    }
    
    [System.Serializable]
    public class Tee
    {
        public string TeeType;
        public bool Enabled;
        public double Distance;
        public Coord Position;
    }

    [System.Serializable]
    public class TeeTypeTotalDistance
    {
        public string TeeType;
        public bool Enabled;
        public double Distance;
        public object Position;
    }
}
