using UnrealBuildTool;
public class SahelRushEditorTarget : TargetRules
{
	public SahelRushEditorTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Editor;
		DefaultBuildSettings = BuildSettingsVersion.Latest;
		IncludeOrderVersion = EngineIncludeOrderVersion.Latest;
		ExtraModuleNames.Add("SahelRush");
	}
}
