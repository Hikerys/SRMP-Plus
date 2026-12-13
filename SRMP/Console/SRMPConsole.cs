using MonomiPark.SlimeRancher.Regions;
using SRMultiplayer.Networking;
using SRMultiplayer.Packets;
using System;
using System.Linq;
using UnityEngine;

namespace SRMultiplayer
{
    enum LogItems
    {
        CLIENT,
        SERVER,
        PLAYERAMMO,
        EXCHANGE
    }

    public class SRMPConsole : MonoBehaviour
    {
        ConsoleWindow console = new ConsoleWindow();
        ConsoleInput input = new ConsoleInput();

        //
        // Create console window, register callbacks
        //
        void Awake()
        {
            DontDestroyOnLoad(gameObject);

            console.Initialize();
            console.SetTitle("SRMP+ " + Globals.DisplayVersion);

            input.OnInputText += OnInputText;

            Application.logMessageReceived += Application_logMessageReceived;

            SRMP.Log(Loc.T("Консоль запущена"));
        }

        private readonly ConsoleFilter filter = new ConsoleFilter();
        private bool displayTrace;

        private void Application_logMessageReceived(string condition, string stackTrace, LogType type)
        {
            string message = displayTrace && !string.IsNullOrEmpty(stackTrace)
                ? condition + Environment.NewLine + stackTrace : condition;
            if (!filter.Accept(type.ToString(), message, out int duplicates)) return;

            if (Console.CursorLeft != 0) input.ClearLine();
            if (duplicates > 0)
            {
                Console.ForegroundColor = ConsoleColor.Gray;
                Console.WriteLine(Loc.T("Повторений сообщения: ") + duplicates);
            }

            Console.ForegroundColor = type == LogType.Warning ? ConsoleColor.Yellow :
                type == LogType.Error || type == LogType.Exception ? ConsoleColor.Red : ConsoleColor.White;
            Console.WriteLine(message);
            input.RedrawInputLine();
        }

        void ConsoleLog(string message)
        {
            SRMP.Log(message, "Console");
        }

        //
        // Text has been entered into the console
        // Run it as a console command
        //
        void OnInputText(string obj)
        {
            var args = obj.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (args.Length == 0) return;
            var cmd = args[0].ToLowerInvariant();
            args = args.Skip(1).ToArray();

            if (!Globals.GameLoaded && cmd != "console" && cmd != "listplayers")
            {
                ConsoleLog(Loc.T("Сначала загрузите ферму."));
                return;
            }

            switch (cmd)
            {
                case "cheat":
                    {
                        if (args.Length > 0)
                        {
                            if (args[0].Equals("money"))
                            {
                                if (args.Length != 2 || !int.TryParse(args[1], out int money) || money == int.MinValue)
                                {
                                    ConsoleLog(Loc.T("Команда cheat money <количество>"));
                                }
                                else
                                {
                                    if (money > 0)
                                        SRSingleton<SceneContext>.Instance.PlayerState.AddCurrency(money);
                                    else
                                        SRSingleton<SceneContext>.Instance.PlayerState.SpendCurrency(-money);
                                }
                            }
                            else if (args[0].Equals("keys"))
                            {
                                if (args.Length != 2 || !int.TryParse(args[1], out int value))
                                {
                                    ConsoleLog(Loc.T("Команда cheat keys <количество>"));
                                }
                                else
                                {
                                    SRSingleton<SceneContext>.Instance.PlayerState.model.keys = value;
                                }
                            }
                            else if (args[0].Equals("allgadgets"))
                            {
                                foreach (var data in (Gadget.Id[])Enum.GetValues(typeof(Gadget.Id)))
                                {
                                    SRSingleton<SceneContext>.Instance.GadgetDirector.model.gadgets[data] = int.MaxValue;
                                }
                                foreach (var data in Identifiable.CRAFT_CLASS.Union(Identifiable.PLORT_CLASS))
                                {
                                    SRSingleton<SceneContext>.Instance.GadgetDirector.model.craftMatCounts[data] = int.MaxValue;
                                }
                            }
                            else if (args[0].Equals("spawn"))
                            {
                                if (args.Length == 2)
                                {
                                    if (Enum.TryParse<Identifiable.Id>(args[1].ToUpper(), out Identifiable.Id id))
                                    {
                                        GameObject prefab = SRSingleton<GameContext>.Instance.LookupDirector.GetPrefab(id);
                                        if (prefab != null)
                                        {
                                            SRBehaviour.InstantiateActor(prefab, SRSingleton<SceneContext>.Instance.GameModel.player.currRegionSetId, SRSingleton<SceneContext>.Instance.GameModel.player.GetPos() + new Vector3(0, 4, 0), Quaternion.identity, false);
                                        }
                                        else
                                        {
                                            ConsoleLog(id + Loc.T(" создать не удалось"));
                                        }
                                    }
                                    else
                                    {
                                        var data = Enum.GetNames(typeof(Identifiable.Id)).Where(n => n.ToLower().Contains(args[1].ToLower()));
                                        SRMP.Log(args[1] + Loc.T(" не найдено. ") + (data.Count() > 0 ? Loc.T(" Возможно, вы имели в виду один из этих вариантов?") : ""));
                                        foreach (var name in data)
                                        {
                                            ConsoleLog(name);
                                        }
                                    }
                                }
                                else if (args.Length == 3 && int.TryParse(args[2], out int amount))
                                {
                                    if (Enum.TryParse<Identifiable.Id>(args[1].ToUpper(), out Identifiable.Id id))
                                    {
                                        GameObject prefab = SRSingleton<GameContext>.Instance.LookupDirector.GetPrefab(id);
                                        if (prefab != null)
                                        {
                                            for (int i = 0; i < amount; i++)
                                            {
                                                SRBehaviour.InstantiateActor(prefab, SRSingleton<SceneContext>.Instance.GameModel.player.currRegionSetId, SRSingleton<SceneContext>.Instance.GameModel.player.GetPos() + new Vector3(0, 4, 0), Quaternion.identity, false);
                                            }
                                        }
                                        else
                                        {
                                            SRMP.Log(id + Loc.T(" создать не удалось"));
                                        }
                                    }
                                    else
                                    {
                                        var data = Enum.GetNames(typeof(Identifiable.Id)).Where(n => n.ToLower().Contains(args[1].ToLower()));
                                        ConsoleLog(args[1] + Loc.T(" не найдено. ") + (data.Count() > 0 ? Loc.T(" Возможно, вы имели в виду один из этих вариантов?") : ""));
                                        foreach (var name in data)
                                        {
                                            ConsoleLog(name);
                                        }
                                    }
                                }
                                else
                                {
                                    ConsoleLog(Loc.T("Команда cheat spawn <ID> (<количество>)"));
                                }
                            }
                        }
                        else
                        {
                            ConsoleLog(Loc.T("Доступные команды"));
                            ConsoleLog(Loc.T("cheat money <количество>"));
                            ConsoleLog(Loc.T("cheat keys <количество>"));
                            ConsoleLog(Loc.T("cheat spawn <ID> (<количество>)"));
                            ConsoleLog("cheat allgadgets");
                        }
                    }
                    break;
                case "tp":
                    {
                        if (args.Length < 1 || args.Length > 2)
                        {
                            ConsoleLog(Loc.T("Команда tp [имя игрока] <назначение>"));
                            return;
                        }

                        // mark target and destination seperately
                        string target = args.Length == 2 ? args[0] : "";
                        string destination = args.Length == 2 ? args[1] : args[0];

                        // mark target transform location
                        PacketPlayerPosition packet = null;
                        string destSummary = "";

                        // first check distination
                        switch (destination.ToLower())
                        {
                            case "home":

                                var home = SRSingleton<SceneContext>.Instance.GetWakeUpDestination();
                                packet = new PacketPlayerPosition()
                                {
                                    Position = home.transform.position,
                                    Rotation = home.transform.eulerAngles.y,
                                    RegionSet = (byte)home.GetRegionSetId()
                                };

                                destSummary = Loc.T("Дом");
                                break;
                            default: //check for a player name
                                var play = Globals.Players.Values.FirstOrDefault(p => p.Username.Equals(destination, StringComparison.CurrentCultureIgnoreCase));

                                if (play == null)
                                {
                                    ConsoleLog(Loc.T("Место назначения не найдено"));
                                    return;
                                }
                                packet = new PacketPlayerPosition()
                                {
                                    Position = play.transform.position,
                                    Rotation = play.transform.eulerAngles.y,
                                    RegionSet = (byte)play.CurrentRegionSet
                                };
                                destSummary = play.Username;
                                break;
                        }

                        if (packet != null)
                        {
                            // set as not load destination
                            packet.OnLoad = false;

                            NetworkPlayer targetPlayer = null;
                            if (target.Length > 0)
                            {
                                targetPlayer = Globals.Players.Values.FirstOrDefault(p => p.Username.Equals(target, StringComparison.CurrentCultureIgnoreCase));
                            }
                            else
                            {
                                targetPlayer = Globals.LocalPlayer;
                            }
                            // check if target is local user
                            if (targetPlayer == null)
                            {
                                ConsoleLog(Loc.T("Игрок не найден"));
                                return;
                            }

                            ConsoleLog(string.Format(Loc.T("Перемещение игрока {0} в {1}"), targetPlayer.Username, destSummary));

                            if (!targetPlayer.IsLocal)
                            {
                                // if a target is located and is not the local player send the teleport command
                                packet.ID = targetPlayer.ID;
                                packet.WeaponY = targetPlayer.GetWeaponLocation();
                                packet.Send();
                                return;
                            }
                            else
                            {
                                // if we have have made it here the tp in question is for the instances player
                                // so move that player
                                SRSingleton<SceneContext>.Instance.player.transform.position = packet.Position;
                                SRSingleton<SceneContext>.Instance.player.transform.eulerAngles = new Vector3(0, packet.Rotation, 0);
                                SRSingleton<SceneContext>.Instance.PlayerState.model.SetCurrRegionSet((RegionRegistry.RegionSetId)packet.RegionSet);
                                // play the teleport animation
                                SRSingleton<Overlay>.Instance.PlayTeleport();
                            }
                        }
                        else
                        {
                            ConsoleLog(Loc.T("Место назначения не найдено"));
                        }
                    }
                    break;
                case "listplayers":
                    {
                        ConsoleLog(Loc.T("Игроки"));
                        foreach (var player in Globals.Players.Values)
                        {
                            SRMP.Log(player.Username);
                        }
                    }
                    break;
                case "sleep":
                    {
                        if (args.Length == 1 && float.TryParse(args[0], out float hours) && hours > 0 && !float.IsInfinity(hours))
                        {
                            SRSingleton<SceneContext>.Instance.TimeDirector.FastForwardTo(SRSingleton<SceneContext>.Instance.TimeDirector.HoursFromNow(hours));
                            ConsoleLog(string.Format(Loc.T("Продолжительность сна в часах — {0}"), args[0]));
                        }
                        else
                        {
                            ConsoleLog(Loc.T("Команда sleep <часы>"));
                        }
                    }
                    break;
                case "console":
                    if (args.Length != 2 || (args[0] != "enable" && args[0] != "disable"))
                    {
                        ConsoleLog(Loc.T("Команда console <enable/disable> <тип сообщений>"));
                        break;
                    }
                    bool enable = args[0] == "enable";
                    if (Enum.TryParse(args[1], true, out LogType type) && Enum.IsDefined(typeof(LogType), type))
                    {
                        filter.SetEnabled(type.ToString(), enable);
                        ConsoleLog(type + Loc.T(enable ? " — сообщения включены" : " — сообщения выключены"));
                    }
                    else if (Enum.TryParse(args[1], true, out LogItems channel) && Enum.IsDefined(typeof(LogItems), channel))
                    {
                        filter.SetEnabled(channel.ToString(), enable);
                        ConsoleLog(channel + Loc.T(enable ? " — вывод журнала включён" : " — вывод журнала выключен"));
                    }
                    else if (args[1].Equals("stacktrace", StringComparison.OrdinalIgnoreCase) ||
                             args[1].Equals("stack_trace", StringComparison.OrdinalIgnoreCase))
                    {
                        displayTrace = enable;
                        ConsoleLog(Loc.T(enable ? "Показ стека включён" : "Показ стека выключен"));
                    }
                    else
                    {
                        ConsoleLog(Loc.T("Неизвестный тип сообщений"));
                        ConsoleLog(Loc.T("Доступные типы "));
                        ConsoleLog(string.Join(", ", Enum.GetNames(typeof(LogType))));
                        ConsoleLog(string.Join(", ", Enum.GetNames(typeof(LogItems))));
                    }
                    break;
            }
        }

        private void Update() => input.Update();

        private void OnDestroy()
        {
            Application.logMessageReceived -= Application_logMessageReceived;
            input.OnInputText -= OnInputText;
            console.Shutdown();
        }
    }
}
