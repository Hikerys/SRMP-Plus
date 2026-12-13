using Lidgren.Network;
using System.Collections.Generic;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PlayerAnimation)]
    public class PacketPlayerAnimation : Packet
    {
        public enum AnimationType : int
        {
            Layer,
            Speed,
            Parameters
        }

        public byte ID;
        public byte Type;
        public struct animateData
        {
            public byte type
            {
                get
                {
                    if (fData.HasValue) return 0;
                    if (bData.HasValue) return 1;
                    if (iData.HasValue) return 2;
                    if (uData.HasValue) return 3;
                    return 8;
                }
            }
            public float? fData;
            public bool? bData;
            public int? iData;
            public ulong? uData;
        }

        public Queue<animateData> internalData { get; set; } = new Queue<animateData>();

        public void Add<T>(T obj)
        {
            switch (obj)
            {
                case float itm:
                    internalData.Enqueue(new animateData() { fData = itm });
                    break;
                case bool itm:
                    internalData.Enqueue(new animateData() { bData = itm });
                    break;
                case int itm:
                    internalData.Enqueue(new animateData() { iData = itm });
                    break;
                case ulong itm:
                    internalData.Enqueue(new animateData() { uData = itm });
                    break;
            }
        }

        public PacketPlayerAnimation() { }
        public PacketPlayerAnimation(NetIncomingMessage im) : base(im) { }

        public override void Serialize(NetOutgoingMessage om)
        {
            base.Serialize(om);

            om.Write(internalData.Count);
            foreach (var data in internalData)
            {
                om.Write(data.type);
                switch (data.type)
                {
                    case 0:
                        om.Write(data.fData.Value);
                        break;
                    case 1:
                        om.Write(data.bData.Value);
                        break;
                    case 2:
                        om.Write(data.iData.Value);
                        break;
                    case 3:
                        om.Write(data.uData.Value);
                        break;
                }
            }
        }

        public override void Deserialize(NetIncomingMessage im)
        {
            base.Deserialize(im);

            internalData = new Queue<animateData>();
            int Count = im.ReadInt32();
            for (int i = 0; i < Count; i++)
            {
                var data = new animateData();
                byte type = im.ReadByte();
                switch (type)
                {
                    case 0:
                        data.fData = im.ReadFloat();
                        break;
                    case 1:
                        data.bData = im.ReadBoolean();
                        break;
                    case 2:
                        data.iData = im.ReadInt32();
                        break;
                    case 3:
                        data.uData = im.ReadUInt64();
                        break;
                }

                internalData.Enqueue(data);
            }
        }
    }
}
