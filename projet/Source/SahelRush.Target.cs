using UnrealBuildTool;
public class SahelRushTarget : TargetRules
{
	public SahelRushTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Game;
		DefaultBuildSettings = BuildSettingsVersion.Latest;
		IncludeOrderVersion = EngineIncludeOrderVersion.Latest;
		ExtraModuleNames.Add("SahelRush");
	}
}
