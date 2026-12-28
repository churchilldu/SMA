// SuperMemo 20 cannot read the HTML component type of element text: SMA corrects the name it compares against.
namespace SuperMemoAssistant.SuperMemo.Natives
{
  using System;
  using System.Linq;
  using System.Text;
  using Anotar.Serilog;
  using Process.NET;
  using Process.NET.Memory;
  using Process.NET.Native.Types;

  public partial class SMNatives
  {
    private static readonly byte[] MixedCaseHtml = Encoding.Unicode.GetBytes("Html");
    private static readonly byte[] UpperCaseHtml = Encoding.Unicode.GetBytes("HTML");

    private IntPtr _htmlComponentTypeName;

    /// <summary>
    ///   SuperMemo 20 upper-cases the component type of the element text that SMA imports, then compares it with "Html":
    ///   an HTML component is never recognized, SuperMemo reports "Unknown element type: HTML" and creates a Text
    ///   component instead. This rewrites the name to "HTML" in <paramref name="process" />. It does nothing when the
    ///   build has no such name or the name is already correct; any other content is left alone and logged.
    /// </summary>
    public void CorrectHtmlComponentTypeName(IProcess process)
    {
      if (_htmlComponentTypeName == IntPtr.Zero)
      {
        LogTo.Debug("HTML component type name not found in this SuperMemo build; nothing to correct");
        return;
      }

      var current = process.Memory.Read(_htmlComponentTypeName, MixedCaseHtml.Length);
      if (current.SequenceEqual(UpperCaseHtml))
        return;

      if (!current.SequenceEqual(MixedCaseHtml))
      {
        LogTo.Warning("HTML component type name at 0x{Address:X} has unexpected content; left unchanged", (long)_htmlComponentTypeName);
        return;
      }

      using (new MemoryProtection(process.Handle, _htmlComponentTypeName, UpperCaseHtml.Length, MemoryProtectionFlags.ExecuteReadWrite))
        process.Memory.Write(_htmlComponentTypeName, UpperCaseHtml);

      LogTo.Debug("Corrected the HTML component type name of SuperMemo");
    }
  }
}
