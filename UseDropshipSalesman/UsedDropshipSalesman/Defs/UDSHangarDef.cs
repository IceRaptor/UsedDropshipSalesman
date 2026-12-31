using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UsedDropshipSalesman.Defs
{
    [JsonObject]
    public class UDSHangarDef
    {
        [JsonRequired]
        public HangarDescription Description { get; set; }

        public int DisplayIndex { get; set; }

        public HangarConstraints Constraints { get; set; }

        public HangarCapacity Capacity { get; set; }


        public record HangarConstraints
        {
            public bool IsMech;
            public bool IsCUVehicle;
            public bool IsCUTrooper;
            public bool IsCUNaval;
            public List<string> HasTag = [];
        }

        public record HangarCapacity
        {
            public int PodCountBase;
            public int PodCountMax;
            public string ExtraPodsStatName; // TODO: Don't like this, fix

            public int TonnageLimitHangar;
            public int TonnageLimitPod;
        }

        public record HangarDescription
        {
            public string Id;
            public string Name;
            public string Icon; // TODO
        }

        public void Init()
        {

        }

        public bool Validate()
        {
            return true;
        }

    }
}
