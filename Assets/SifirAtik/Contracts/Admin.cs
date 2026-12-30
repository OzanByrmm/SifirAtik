using System.Collections.Generic;

namespace SifirAtik.Contracts
{
    /// <summary>Yönetici panelinden gelen komut: "hava.baslat" + "firtina" gibi.</summary>
    public readonly struct AdminCommand
    {
        public readonly string Id, Arg; public readonly float Value;
        public AdminCommand(string id, string arg = "", float value = 0) { Id = id; Arg = arg; Value = value; }
    }

    /// <summary>Panelde bir komutu gösterir: grup, düğme yazısı ve gönderilecek komut.</summary>
    public readonly struct AdminOption
    {
        public readonly string Group, Label; public readonly AdminCommand Command;
        public AdminOption(string group, string label, AdminCommand command) { Group = group; Label = label; Command = command; }
    }

    /// <summary>Yönetici panelinden denenebilen sistem.</summary>
    public interface IAdminTestable
    {
        IEnumerable<AdminOption> Options();
        /// <summary>Komut bu sisteme ait değilse false; message oyuncuya gösterilir.</summary>
        bool Run(in AdminCommand command, out string message);
    }

    public interface IAdminCommandBus { void Register(IAdminTestable system); bool Send(in AdminCommand command, out string message); }
}
