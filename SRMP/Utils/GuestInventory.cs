using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Mode = PlayerState.AmmoMode;

namespace SRMultiplayer
{
    internal static class GuestInventory
    {
        private static string SavePath()
        {
            if (!PlayerSaveFile.IsWorldFileName(Globals.CurrentGameName))
                throw new InvalidDataException("Invalid guest world name.");
            return Path.Combine(SRMP.ModDataPath, Globals.CurrentGameName + ".player");
        }

        internal static void Restore()
        {
            var path = SavePath();
            var ammo = SRSingleton<SceneContext>.Instance.PlayerState.model.ammoDict;
            var bytes = PlayerSaveFile.Read(path, Validate, out bool recovered);
            if (bytes != null)
                Decode(bytes, ammo);
            SRMP.Log(recovered ? "Restored guest inventory from .bak." :
                bytes == null ? "First visit, no guest inventory yet." : "Guest inventory verified and loaded.", "SAVE");
            if (recovered)
                ChatUI.Instance.AddSystemMessage("Вакпак восстановлен из резервной копии.");
        }

        internal static void Save()
        {
            var ammo = SRSingleton<SceneContext>.Instance.PlayerState.model.ammoDict;
            PlayerSaveFile.Write(SavePath(), stream => Encode(stream, ammo), Validate);
        }

        // Preserve the inventory format so existing .player files work without migration.
        internal static void Encode(Stream stream, Dictionary<Mode, AmmoModel> ammo)
        {
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(ammo.Count);
                foreach (var pair in ammo)
                {
                    writer.Write(checked((byte)pair.Key));
                    writer.Write(pair.Value.usableSlots);
                    writer.Write(pair.Value.slots.Length);
                    foreach (var slot in pair.Value.slots)
                    {
                        writer.Write(slot != null);
                        if (slot == null) continue;
                        writer.Write(checked((ushort)slot.id));
                        writer.Write(slot.count);
                        writer.Write(slot.emotions != null);
                        if (slot.emotions == null) continue;
                        writer.Write(slot.emotions.Count);
                        foreach (var emotion in slot.emotions)
                        {
                            writer.Write(checked((ushort)emotion.Key));
                            writer.Write(emotion.Value);
                        }
                    }
                }
            }
        }

        internal static void Validate(byte[] bytes) => Decode(bytes, null);

        internal static void Decode(byte[] bytes, Dictionary<Mode, AmmoModel> target)
        {
            // Validate every mode and slot before changing the live player.
            var parsed = new Dictionary<Mode, AmmoModel>();
            try
            {
                using (var reader = new BinaryReader(new MemoryStream(bytes, false)))
                {
                    if (reader.ReadInt32() != 2) throw new InvalidDataException("Invalid ammo mode count.");
                    for (int i = 0; i < 2; i++)
                    {
                        var mode = (Mode)reader.ReadByte();
                        int usable = reader.ReadInt32();
                        int count = reader.ReadInt32();
                        if (parsed.ContainsKey(mode) || (mode != Mode.DEFAULT && mode != Mode.NIMBLE_VALLEY) ||
                            count != (mode == Mode.DEFAULT ? 5 : 3) || usable < 1 || usable > count)
                            throw new InvalidDataException("Invalid ammo mode or slot count.");
                        var slots = new Ammo.Slot[count];
                        for (int j = 0; j < count; j++)
                        {
                            if (!ReadFlag(reader)) continue;
                            var id = (Identifiable.Id)reader.ReadUInt16();
                            int amount = reader.ReadInt32();
                            if (amount < 0 || (id == Identifiable.Id.NONE && amount != 0) ||
                                !Enum.IsDefined(typeof(Identifiable.Id), id))
                                throw new InvalidDataException("Invalid inventory item.");
                            var slot = slots[j] = new Ammo.Slot(id, amount);
                            if (!ReadFlag(reader)) continue;
                            int emotions = reader.ReadInt32();
                            if (emotions < 0 || emotions > 4)
                                throw new InvalidDataException("Invalid slime emotion count.");
                            slot.emotions = new SlimeEmotionData();
                            for (int k = 0; k < emotions; k++)
                            {
                                var key = (SlimeEmotions.Emotion)reader.ReadUInt16();
                                float value = reader.ReadSingle();
                                if (!Enum.IsDefined(typeof(SlimeEmotions.Emotion), key) ||
                                    slot.emotions.ContainsKey(key) || float.IsNaN(value) || float.IsInfinity(value))
                                    throw new InvalidDataException("Invalid slime emotion.");
                                slot.emotions.Add(key, value);
                            }
                        }
                        parsed.Add(mode, new AmmoModel { slots = slots, usableSlots = usable });
                    }
                    if (reader.BaseStream.Position != bytes.Length)
                        throw new InvalidDataException("Extra data after inventory.");
                }
            }
            catch (EndOfStreamException e)
            {
                throw new InvalidDataException("Truncated guest inventory.", e);
            }
            if (target == null) return;
            foreach (var mode in parsed.Keys)
                if (!target.TryGetValue(mode, out var model) || model == null)
                    throw new InvalidOperationException("Player inventory is not initialized.");
            foreach (var pair in parsed)
            {
                target[pair.Key].slots = pair.Value.slots;
                target[pair.Key].usableSlots = pair.Value.usableSlots;
            }
        }

        private static bool ReadFlag(BinaryReader reader)
        {
            byte flag = reader.ReadByte();
            if (flag > 1) throw new InvalidDataException("Invalid inventory flag.");
            return flag != 0;
        }
    }
}
