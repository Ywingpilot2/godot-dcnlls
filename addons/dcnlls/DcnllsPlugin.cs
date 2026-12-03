#if TOOLS
using DCNLLS.Developer;
using DCNLLS.Editor;
using DCNLLS.Levels;
using DCNLLS.Logic.Blueprints.Export;
using DCNLLS.Metadata;
using DCNLLS.Networking.LobbyManagement;
using DCNLLS.ProfileOptions;
using DCNLLS.VersionControl;
using Godot;
using Godot.Collections;

namespace DCNLLS;

[Tool]
public partial class DcnllsPlugin : EditorPlugin
{
	private BlueprintEditorExportPlugin _blueprintExportPlugin = new BlueprintEditorExportPlugin();
	private VersionControlExportPlugin _versionControlExportPlugin = new VersionControlExportPlugin();
	public override void _EnterTree()
	{
		// TODO: simplify this code
		// Theres a lot of duplicate code here that could be simplified
		
		// Loading Scene
		if (!ProjectSettings.HasSetting(Lobby.LOADING_SCENE_PATH))
		{
			ProjectSettings.SetSetting(Lobby.LOADING_SCENE_PATH, "Res://");
		}
		ProjectSettings.SetInitialValue(Lobby.LOADING_SCENE_PATH, "Res://");
		ProjectSettings.SetAsBasic(Lobby.LOADING_SCENE_PATH, true);
		ProjectSettings.AddPropertyInfo(new Dictionary
		{
			{"name", Lobby.LOADING_SCENE_PATH},
			{"type", (int)Variant.Type.String},
			{"hint", (int)PropertyHint.File},
			{"hint_string", "*.tscn"}
		});
		
		// Bot names
		if (!ProjectSettings.HasSetting(Lobby.BOT_NAMES_PATH))
		{
			ProjectSettings.SetSetting(Lobby.BOT_NAMES_PATH, new Array<string>
			{
				"Buddy Bot",
				"Blue Bot",
				"Red Bot",
				"Purple Bot",
				"Babbot",
				"Tyler"
			});
		}
		ProjectSettings.SetInitialValue(Lobby.BOT_NAMES_PATH, new Array<string>
		{
			"Buddy Bot",
			"Blue Bot",
			"Red Bot",
			"Purple Bot",
			"Babbot",
			"Tyler"
		});
		ProjectSettings.SetAsBasic(Lobby.BOT_NAMES_PATH, true);
		ProjectSettings.AddPropertyInfo(new Dictionary
		{
			{"name", Lobby.BOT_NAMES_PATH},
			{"type", (int)Variant.Type.Array},
			{"hint", (int)PropertyHint.ArrayType},
			{"hint_string", "String"}
		});
		
		// Level manager
		if (!ProjectSettings.HasSetting(LevelManager.LEVEL_MANAGER_PATH))
		{
			ProjectSettings.SetSetting(LevelManager.LEVEL_MANAGER_PATH, "Res://");
		}
		ProjectSettings.SetInitialValue(LevelManager.LEVEL_MANAGER_PATH, "Res://");
		ProjectSettings.SetAsBasic(LevelManager.LEVEL_MANAGER_PATH, true);
		ProjectSettings.AddPropertyInfo(new Dictionary
		{
			{"name", LevelManager.LEVEL_MANAGER_PATH},
			{"type", (int)Variant.Type.String},
			{"hint", (int)PropertyHint.File},
			{"hint_string", "*.tres"}
		});
		
		// Options database
		if (!ProjectSettings.HasSetting(ProfileOptionsManager.PROFILE_OPTION_DATABASE_PATH))
		{
			ProjectSettings.SetSetting(ProfileOptionsManager.PROFILE_OPTION_DATABASE_PATH, "Res://");
		}
		ProjectSettings.SetInitialValue(ProfileOptionsManager.PROFILE_OPTION_DATABASE_PATH, "Res://");
		ProjectSettings.SetAsBasic(ProfileOptionsManager.PROFILE_OPTION_DATABASE_PATH, true);
		ProjectSettings.AddPropertyInfo(new Dictionary
		{
			{"name", ProfileOptionsManager.PROFILE_OPTION_DATABASE_PATH},
			{"type", (int)Variant.Type.String},
			{"hint", (int)PropertyHint.File},
			{"hint_string", "*.tres"}
		});
		
		// MetaDatabase
		if (!ProjectSettings.HasSetting(MetaDataManager.METADATA_GROUPS_PATH))
		{
			ProjectSettings.SetSetting(MetaDataManager.METADATA_GROUPS_PATH, "Res://");
		}
		ProjectSettings.SetInitialValue(MetaDataManager.METADATA_GROUPS_PATH, "Res://");
		ProjectSettings.SetAsBasic(MetaDataManager.METADATA_GROUPS_PATH, true);
		ProjectSettings.AddPropertyInfo(new Dictionary
		{
			{"name", MetaDataManager.METADATA_GROUPS_PATH},
			{"type", (int)Variant.Type.String},
			{"hint", (int)PropertyHint.File},
			{"hint_string", "*.tres"}
		});
		
		// Autotest database
		if (!ProjectSettings.HasSetting(DeveloperConsole.TEST_DATABASE_PATH))
		{
			ProjectSettings.SetSetting(DeveloperConsole.TEST_DATABASE_PATH, "Res://");
		}
		ProjectSettings.SetInitialValue(DeveloperConsole.TEST_DATABASE_PATH, "Res://");
		ProjectSettings.SetAsBasic(DeveloperConsole.TEST_DATABASE_PATH, true);
		ProjectSettings.AddPropertyInfo(new Dictionary
		{
			{"name", DeveloperConsole.TEST_DATABASE_PATH},
			{"type", (int)Variant.Type.String},
			{"hint", (int)PropertyHint.File},
			{"hint_string", "*.tres"}
		});
		
		AddAutoloadSingleton("GameRootSingleton", "res://addons/dcnlls/Src/GameRoot.cs");
		AddAutoloadSingleton("RaycasterSingleton", "res://addons/dcnlls/Src/Physics/RayCaster.cs");
		AddAutoloadSingleton("DeveloperConsoleSingleton", "res://addons/dcnlls/Src/Developer/DeveloperConsole.cs");
		AddAutoloadSingleton("NutSingleton", "res://addons/dcnlls/Src/Networking/Management/NUT.cs");
		AddAutoloadSingleton("LobbySingleton", "res://addons/dcnlls/Src/Networking/LobbyManagement/Lobby.cs");
		AddAutoloadSingleton("ProfileOptionsSingleton", "res://addons/dcnlls/Src/ProfileOptions/ProfileOptionsManager.cs");
		AddAutoloadSingleton("CursorManagerSingleton", "res://addons/dcnlls/Src/UX/CursorManager.cs");
		AddAutoloadSingleton("MetaDataManagerSingleton", "res://addons/dcnlls/Src/Metadata/MetaDataManager.cs");
		
		AddCustomType("LevelRoot", "Node", GD.Load<Script>("res://addons/dcnlls/Src/Levels/LevelRoot.cs"), GD.Load<Texture2D>("res://addons/dcnlls/Data/Icons/house.svg"));
		AddCustomType("LoadMaster", "Node", GD.Load<Script>("res://addons/dcnlls/Src/Levels/LoadMaster.cs"), GD.Load<Texture2D>("res://addons/dcnlls/Data/Icons/load-master.svg"));
		AddCustomType("LevelManager", "Resource", GD.Load<Script>("res://addons/dcnlls/Src/Levels/LevelManager.cs"), GD.Load<Texture2D>("res://addons/dcnlls/Data/Icons/earth-africa-europe.svg"));
		AddCustomType("NetworkRegistry", "Node", GD.Load<Script>("res://addons/dcnlls/Src/Networking/Registry/NetworkRegistry.cs"), GD.Load<Texture2D>("res://addons/dcnlls/Data/Icons/database.svg"));
		AddCustomType("LevelInfo", "Resource", GD.Load<Script>("res://addons/dcnlls/Src/Levels/Info/LevelInfo.cs"), GD.Load<Texture2D>("res://addons/dcnlls/Data/Icons/id-card.svg"));
		AddCustomType("ProfileOptionsDatabase", "Resource", GD.Load<Script>("res://addons/dcnlls/Src/ProfileOptions/ProfileOptionDatabase.cs"), GD.Load<Texture2D>("res://addons/dcnlls/Data/Icons/database.svg"));

		AddExportPlugin(_blueprintExportPlugin);
		AddExportPlugin(_versionControlExportPlugin);
		BlueprintEditor blueprintEditor = GD.Load<PackedScene>("res://addons/dcnlls/Data/Editor/BlueprintEditor.tscn").Instantiate<BlueprintEditor>();
		blueprintEditor.IsInEditor = true;
		AddControlToBottomPanel(blueprintEditor, "Blueprint Editor");
	}

	public override void _ExitTree()
	{
		RemoveAutoloadSingleton("RaycasterSingleton");
		RemoveAutoloadSingleton("DeveloperConsoleSingleton");
		RemoveAutoloadSingleton("NutSingleton");
		RemoveAutoloadSingleton("LobbySingleton");
		RemoveAutoloadSingleton("ProfileOptionsSingleton");
		RemoveAutoloadSingleton("CursorManagerSingleton");
		RemoveAutoloadSingleton("MetaDataManagerSingleton");
		
		RemoveCustomType("LevelRoot");
		RemoveCustomType("LoadMaster");
		RemoveCustomType("NetworkRegistry");
		RemoveCustomType("LevelInfo");
		RemoveCustomType("BaseCondition");
		RemoveCustomType("BasePropertySource");
		
		RemoveExportPlugin(_blueprintExportPlugin);
		RemoveExportPlugin(_versionControlExportPlugin);
	}
}
#endif
