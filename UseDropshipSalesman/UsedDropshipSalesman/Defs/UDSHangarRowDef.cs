using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UsedDropshipSalesman.Defs
{
    [JsonObject]
    public class UDSHangarRowDef
    {
        [JsonRequired]
        public HangarDescription Description { get; set; }

        public HangarConstraints Constraints { get; set; }

        public record HangarConstraints
        {
            public bool IsMech;
            public bool IsCUVehicle;
            public bool IsCUTrooper;
            public bool IsCUNaval;
            public List<string> HasTag = [];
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
