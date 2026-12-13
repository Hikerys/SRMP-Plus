using System;

namespace SRMultiplayer.Networking
{
    [Serializable, Newtonsoft.Json.JsonObject(ItemRequired = Newtonsoft.Json.Required.Always)]
    public struct NetworkPlayerSave
    {
        public string LastUsername;
        public float PositionX;
        public float PositionY;
        public float PositionZ;
        public float Rotation;
        public float WeaponY;
        public byte RegionSet;
    }
}
