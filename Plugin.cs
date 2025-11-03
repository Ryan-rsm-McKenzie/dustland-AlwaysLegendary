using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine.UIElements;

namespace AlwaysLegendary;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
  internal static ManualLogSource Log;

  public void Awake()
  {
    Log = this.Logger;

    var assembly = Assembly.GetExecutingAssembly();
    Harmony harmony = new(MyPluginInfo.PLUGIN_GUID);
    harmony.PatchAll(assembly);
  }
}

[HarmonyPatch(typeof(SynthesisController))]
[HarmonyPatch(nameof(SynthesisController.CraftSynthesis))]
class Patch
{
  public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
  {
    var matcher = new CodeMatcher(instructions);
    CodeMatch[] pattern = [
      new(OpCodes.Ldloc_0),
      new(OpCodes.Ldarg_0),
      new(OpCodes.Ldarg_1),
      new(OpCodes.Ldc_R4, (float)10),
      new(OpCodes.Call, AccessTools.Method(
      type: typeof(SynthesisController),
      name: "GetQualityPercentage",
      parameters: [typeof(int), typeof(float)]
      )),
      new(OpCodes.Bge_Un)
    ];
    matcher
      .Start()
      .MatchForward(useEnd: false, pattern);
    if (matcher.IsInvalid) {
      Plugin.Log.LogError("failed to match legendary skill check");
      return instructions;
    }

    var labels = matcher.Labels;
    matcher.RemoveInstructions(pattern.Length);
    matcher.Labels = labels;

    Plugin.Log.LogDebug("patched legendary skill check");
    return matcher.Instructions();
  }
}
