# Test report, seed 1

**169 tests: 169 passed, 0 failed, 0 skipped.**

Unity 6000.3.26f1 on Windows 11, with a simulated player and a simulated room. Not a phone test.

| Suite | Total | Passed | Failed | Skipped | Time | Started (UTC) |
| --- | --- | --- | --- | --- | --- | --- |
| EditMode | 79 | 79 | 0 | 0 | 5 s | 2027-01-01 09:38:18Z |
| PlayMode | 90 | 90 | 0 | 0 | 421 s | 2027-01-01 09:38:56Z |

## Complete fights in this run

- Idle player lost after 22s in wave 1
- Full Won in 258s, damage taken 1849, kills 110, most active 5, sounds ArenaPlaced=1 WaveStart=10 RobotAppears=110 PlayerShot=870 RobotHit=803 RobotDestroyed=109 WaveClear=10 RobotWarning=208 Reload=36 RobotShot=137 PlayerHurt=315
- Animations seen: Boss.Appear Boss.Die Boss.Hit Boss.Idle Boss.Move Boss.Strike Boss.StrikeShot Boss.WindUp Boss.WindUpShot Chaser.Appear Chaser.Die Chaser.Hit Chaser.Idle Chaser.Move Chaser.Strike Chaser.WindUp Shooter.Appear Shooter.Die Shooter.Hit Shooter.Idle Shooter.Move Shooter.Strike Shooter.WindUp
- Rapid Assault Won in 27s, health 100, score 4350, kills 8, most active 2
- RealWorldAR First to Five: Completed, 5 : 0, kills 5, 28s, YOU  5 , KESTREL  0
- Foundry First to Five: Completed, 5 : 0, kills 5, 30s, YOU  5 , KESTREL  0
- RealWorldAR Champion: Defeated, 0 : 5, kills 0, 110s, KESTREL  5 , YOU  0
- Foundry Champion: Defeated, 0 : 5, kills 0, 114s, KESTREL  5 , YOU  0
- RealWorldAR Free-for-All: Defeated, 4th of 4, kills 0, 226s, MIREA  7 , HALDEN  6 , KESTREL  5 , YOU  0
- Foundry Free-for-All: Defeated, 4th of 4, kills 0, 246s, MIREA  6 , HALDEN  4 , KESTREL  2 , YOU  0
- RealWorldAR Hold the Zone: Completed, 40 : 0, kills 19, 46s, YOUR SQUAD  40 , RIVALS  0
- Foundry Hold the Zone: Completed, 40 : 0, kills 17, 47s, YOUR SQUAD  40 , RIVALS  0
- RealWorldAR Elimination: Defeated, 10 : 12, kills 0, 146s, RIVALS  12 , YOUR SQUAD  10
- Foundry Elimination: Defeated, 6 : 12, kills 0, 176s, RIVALS  12 , YOUR SQUAD  6
- RealWorldAR The Warden: Completed, Boss phase 3 of 3, score 3750, kills 5, 19s
- Foundry The Warden: Completed, Boss phase 3 of 3, score 3750, kills 5, 24s
- RealWorldAR Data Recovery: Completed, Cores recovered 5 of 5, score 3350, kills 7, 32s
- Foundry Data Recovery: Completed, Cores recovered 5 of 5, score 3450, kills 8, 32s
- RealWorldAR 60-Second Drill: Completed, Accuracy 90 % (237 of 262), score 10250, kills 88, 66s
- Foundry 60-Second Drill: Completed, Accuracy 77 % (202 of 264), score 8900, kills 76, 66s
- Foundry Full Survival: Abandoned, Wave reached 1 of 10, score 550, kills 3, 10s
- Foundry Rapid Assault: Completed, Wave reached 3 of 3, score 4350, kills 8, 29s
- Foundry Free Practice: Abandoned, Accuracy 68 % (429 of 635), score 10750, kills 92, 156s
- RealWorldAR Hold the Line: Completed, Time held 01:30 of 01:30, score 9000, kills 60, 97s
- Foundry Hold the Line: Completed, Time held 01:30 of 01:30, score 8900, kills 59, 97s
- Foundry Sabotage: Defeated, Reactors destroyed 0 of 3, score 0, kills 0, 12s
- RealWorldAR Sabotage: Completed, Reactors destroyed 3 of 3, score 3450, kills 10, 36s
- Foundry Sabotage: Completed, Reactors destroyed 3 of 3, score 2700, kills 4, 26s
- RealWorldAR Sabotage: Completed, Reactors destroyed 3 of 3, score 2250, kills 0, 18s
- Foundry Sabotage: Completed, Reactors destroyed 3 of 3, score 2250, kills 0, 18s
- RealWorldAR Warden Prime: won, Boss phase 3 of 3, kills 9, 26s
- Foundry Warden Prime: won, Boss phase 3 of 3, kills 9, 34s
- RealWorldAR Full Survival: won, Wave reached 10 of 10, kills 110, 252s
- Foundry Full Survival: won, Wave reached 10 of 10, kills 110, 269s
- RealWorldAR Champion: won, Final score 5 : 0, kills 5, 34s
- Foundry Champion: won, Final score 5 : 0, kills 5, 35s
- RealWorldAR Elimination: won, Final score 12 : 0, kills 10, 25s
- Foundry Elimination: won, Final score 12 : 0, kills 11, 27s
- RealWorldAR Free-for-All: won, Final place 1st of 4, kills 7, 18s
- Foundry Free-for-All: won, Final place 1st of 4, kills 7, 20s
- Walked 4.3 m around the screen in 40 ticks

## EditMode

| Test | Result | Time |
| --- | --- | --- |
| ArRuleTests.EveryPhase_TellsThePlayerWhatToDo | Passed | 0.02 s |
| ArRuleTests.Flow_AnchorFinishesWhileTrackingIsLost | Passed | 0.00 s |
| ArRuleTests.Flow_FailedAnchorAndUnsupportedDevice | Passed | 0.00 s |
| ArRuleTests.Flow_ScanPlaceLoseRecoverAndRefusePermission | Passed | 0.00 s |
| ArRuleTests.Placement_RejectsUnsuitableSpots | Passed | 0.00 s |
| ArRuleTests.Surfaces_BlockTablesAndWalls_ButNotTheFloorOrCeiling | Passed | 0.00 s |
| ArRuleTests.TheFoundry_IsOffered_WheneverArIsNotGettingAnywhere | Passed | 0.00 s |
| CombatRuleTests.Animations_MatchTheAct_AndNeverHideAWarning | Passed | 0.00 s |
| CombatRuleTests.Boss_ClawsUpClose_ShootsFromAfar_AndSpeedsUpWhenHurt | Passed | 0.00 s |
| CombatRuleTests.Boss_ClosesInBetweenShots_UntilItCanClaw(True) | Passed | 0.00 s |
| CombatRuleTests.Boss_ClosesInBetweenShots_UntilItCanClaw(False) | Passed | 0.00 s |
| CombatRuleTests.Boss_StartsAlone_AndHelpMustAlsoBeDefeated | Passed | 0.00 s |
| CombatRuleTests.Chaser_WarnsBeforeAttacking_AndCanBeDodged | Passed | 0.00 s |
| CombatRuleTests.Config_ChangesHealthPacingAndDifficulty | Passed | 0.01 s |
| CombatRuleTests.EdgeArrows_PointTheShortWayRound | Passed | 0.00 s |
| CombatRuleTests.EverySound_HasItsOwnClip | Passed | 0.00 s |
| CombatRuleTests.GeneratedCombatAssets_AreComplete | Passed | 0.12 s |
| CombatRuleTests.Magazine_FireRateReloadAndReserve | Passed | 0.00 s |
| CombatRuleTests.Missions_KeepSendingRobots_AndNeverWinByClearingThem | Passed | 0.01 s |
| CombatRuleTests.PracticeRobots_MoveButNeverAttack(Chaser) | Passed | 0.00 s |
| CombatRuleTests.PracticeRobots_MoveButNeverAttack(Shooter) | Passed | 0.00 s |
| CombatRuleTests.PracticeRobots_MoveButNeverAttack(Boss) | Passed | 0.00 s |
| CombatRuleTests.PracticeRobots_MoveButNeverAttack(Rival) | Passed | 0.00 s |
| CombatRuleTests.SafeSpawn_KeepsOutOfTheNextRoomAndFurniture_AndFindsTheOnlyFreePlace | Passed | 0.01 s |
| CombatRuleTests.SafeSpawn_NeverCrowdsPlayerOrEnemies | Passed | 0.01 s |
| CombatRuleTests.Shooter_NeedsClearView_ShootsAndStrafes | Passed | 0.00 s |
| CombatRuleTests.Vitals_ShieldDamageAndDeath | Passed | 0.00 s |
| CombatRuleTests.Waves_SpawnEverything_AndWinOnlyWhenTheFinalWaveIsEmpty(True) | Passed | 0.00 s |
| CombatRuleTests.Waves_SpawnEverything_AndWinOnlyWhenTheFinalWaveIsEmpty(False) | Passed | 0.00 s |
| GameSessionTests.FirstOutcomeWins | Passed | 0.00 s |
| GameSessionTests.PausedTime_IsNotCounted | Passed | 0.00 s |
| GameSessionTests.TimeFormatting(0,"00:00") | Passed | 0.00 s |
| GameSessionTests.TimeFormatting(65.9d,"01:05") | Passed | 0.00 s |
| GameSessionTests.TimeFormatting(3725,"62:05") | Passed | 0.00 s |
| GameStateTests.InvalidChange_IsRejected(MainMenu,Paused) | Passed | 0.00 s |
| GameStateTests.InvalidChange_IsRejected(MainMenu,Playing) | Passed | 0.00 s |
| GameStateTests.InvalidChange_IsRejected(Playing,Results) | Passed | 0.00 s |
| GameStateTests.InvalidChange_IsRejected(Paused,Paused) | Passed | 0.00 s |
| GameStateTests.InvalidChange_IsRejected(Loading,Loading) | Passed | 0.00 s |
| GameStateTests.InvalidChange_IsRejected(Results,Booting) | Passed | 0.00 s |
| GameStateTests.NormalRoute_IsAccepted_AndReported | Passed | 0.00 s |
| PlayerProfileTests.OlderSave_WithoutNewFields_StillLoads | Passed | 0.00 s |
| PlayerProfileTests.Rename_CleansInput("  Nova  ","Nova") | Passed | 0.00 s |
| PlayerProfileTests.Rename_CleansInput("","Operator") | Passed | 0.00 s |
| PlayerProfileTests.Rename_CleansInput(null,"Operator") | Passed | 0.00 s |
| PlayerProfileTests.Rename_CleansInput("<b>X</b>","bX/b") | Passed | 0.00 s |
| PlayerProfileTests.Rename_CleansInput("ABCDEFGHIJKLMNOPQRST","ABCDEFGHIJKLMNOP") | Passed | 0.00 s |
| ProgressTests.Achievements_AreAwardedOnce_WithTheirReward | Passed | 0.00 s |
| ProgressTests.Arsenal_HasEveryWeaponOnce_WithWorkingNumbers | Passed | 0.00 s |
| ProgressTests.Levels_OnlyGoUp | Passed | 0.00 s |
| ProgressTests.Match_EndsAtTheTarget_OrWithTheLeader_OrInSuddenDeath | Passed | 0.00 s |
| ProgressTests.NoScreenShowsDeveloperText(Boot) | Passed | 0.35 s |
| ProgressTests.NoScreenShowsDeveloperText(MainMenu) | Passed | 0.55 s |
| ProgressTests.NoScreenShowsDeveloperText(ModeSelect) | Passed | 0.32 s |
| ProgressTests.NoScreenShowsDeveloperText(ARCombat) | Passed | 0.40 s |
| ProgressTests.NoScreenShowsDeveloperText(Foundry) | Passed | 0.31 s |
| ProgressTests.NoScreenShowsDeveloperText(Results) | Passed | 0.28 s |
| ProgressTests.OldSave_KeepsItsProgress_AndGetsCredits | Passed | 0.00 s |
| ProgressTests.Shop_NeedsLevelAndCredits_AndNeverChargesTwice | Passed | 0.00 s |
| ProjectSetupTests.Android_IsConfiguredForLandscapeARCore | Passed | 0.00 s |
| ProjectSetupTests.BuildSettings_ListEveryScene_StartingWithBoot | Passed | 0.00 s |
| ProjectSetupTests.Catalog_HasEveryModeOnce_AndAllArePlayable | Passed | 0.01 s |
| ProjectSetupTests.IOS_HasEveryIcon_IncludingTheStoreIcon | Passed | 0.00 s |
| ProjectSetupTests.IOS_IsConfiguredForLandscapeARKit | Passed | 0.00 s |
| ProjectSetupTests.Models_HaveAProperNormalAndTangentEverywhere | Passed | 0.32 s |
| ProjectSetupTests.Prefabs_HaveNoMissingScriptsOrReferences | Passed | 0.02 s |
| ProjectSetupTests.Rendering_UsesUrpAtEveryQualityLevel | Passed | 0.00 s |
| ProjectSetupTests.Scenes_HaveNoMissingScriptsOrReferences(Boot) | Passed | 0.25 s |
| ProjectSetupTests.Scenes_HaveNoMissingScriptsOrReferences(MainMenu) | Passed | 0.47 s |
| ProjectSetupTests.Scenes_HaveNoMissingScriptsOrReferences(ModeSelect) | Passed | 0.29 s |
| ProjectSetupTests.Scenes_HaveNoMissingScriptsOrReferences(ARCombat) | Passed | 0.37 s |
| ProjectSetupTests.Scenes_HaveNoMissingScriptsOrReferences(Foundry) | Passed | 0.30 s |
| ProjectSetupTests.Scenes_HaveNoMissingScriptsOrReferences(Results) | Passed | 0.27 s |
| SafeAreaTests.IPhone14ProMaxLandscape_ClearsIslandAndHomeIndicator | Passed | 0.00 s |
| SaveServiceTests.MissingFile_LoadsDefaults | Passed | 0.01 s |
| SaveServiceTests.SavedValues_SurviveReload | Passed | 0.01 s |
| SaveServiceTests.UnreadableMain_RestoresBackup_AndNextSaveKeepsIt("{ broken") | Passed | 0.02 s |
| SaveServiceTests.UnreadableMain_RestoresBackup_AndNextSaveKeepsIt("") | Passed | 0.01 s |
| SaveServiceTests.UnreadableMain_RestoresBackup_AndNextSaveKeepsIt("{\"version\":999}") | Passed | 0.01 s |

## PlayMode

| Test | Result | Time |
| --- | --- | --- |
| ArSceneTests.Arena_IsAnchored_StaysPut_AndCanBeMoved | Passed | 1.51 s |
| ArSceneTests.Camera_FollowsThePhone_AndBothSurfaceKindsAreRequested | Passed | 0.65 s |
| ArSceneTests.FailedAnchor_LetsThePlayerTryAgain | Passed | 0.72 s |
| ArSceneTests.LostTracking_IsExplained_Recovers_AndOffersARescan | Passed | 13.31 s |
| ArSceneTests.Reticle_AcceptsTheFloor_RefusesTableAndWall | Passed | 0.72 s |
| ArSceneTests.WithoutArSupport_ThePlayerIsTold | Passed | 0.58 s |
| CombatSceneTests.Ammo_RunsOut_Reloads_AndIsResupplied | Passed | 0.90 s |
| CombatSceneTests.ArArena_FightAroundFurniture_AndHoldWhenTrackingIsLost | Passed | 5.08 s |
| CombatSceneTests.DoingNothing_LosesTheFight | Passed | 3.94 s |
| CombatSceneTests.FullSurvival_TenWavesThenBoss_NeverMoreThanFive | Passed | 15.29 s |
| CombatSceneTests.Furniture_StopsShotsAndBolts | Passed | 0.92 s |
| CombatSceneTests.Pausing_StopsTheFight | Passed | 1.40 s |
| CombatSceneTests.RapidAssault_IsWonFromStartToResults | Passed | 5.18 s |
| CombatSceneTests.Warden_ReachesThePlayer_AndClaws | Passed | 1.96 s |
| MatchModeTests.Difficulty_ReallyChangesTheRobots | Passed | 2.07 s |
| MatchModeTests.Duel_IsFoughtToFivePoints_AndTheRivalComesBack(RealWorldAR) | Passed | 4.31 s |
| MatchModeTests.Duel_IsFoughtToFivePoints_AndTheRivalComesBack(Foundry) | Passed | 4.57 s |
| MatchModeTests.Duel_IsLost_WhenThePlayerDoesNotFight(RealWorldAR) | Passed | 8.67 s |
| MatchModeTests.Duel_IsLost_WhenThePlayerDoesNotFight(Foundry) | Passed | 8.88 s |
| MatchModeTests.EveryWeapon_FiresReloadsAndHurts | Passed | 3.91 s |
| MatchModeTests.FreeForAll_EveryoneFightsEveryone(RealWorldAR) | Passed | 15.32 s |
| MatchModeTests.FreeForAll_EveryoneFightsEveryone(Foundry) | Passed | 16.52 s |
| MatchModeTests.HoldTheZone_IsWonBySecondsInTheRing(RealWorldAR) | Passed | 5.28 s |
| MatchModeTests.HoldTheZone_IsWonBySecondsInTheRing(Foundry) | Passed | 6.64 s |
| MatchModeTests.TeamBattle_AlliesAndRivalsReallyFightEachOther(RealWorldAR) | Passed | 11.06 s |
| MatchModeTests.TeamBattle_AlliesAndRivalsReallyFightEachOther(Foundry) | Passed | 12.67 s |
| MatchModeTests.Training_IsFinishedByReallyDoingEachStep | Passed | 3.03 s |
| NavigationTests.Boot_ContinuesToMenu | Passed | 2.91 s |
| NavigationTests.DoubleTap_IsRejected | Passed | 1.64 s |
| NavigationTests.EveryMode_RunsMenuToResultsAndBack(RealWorldAR) | Passed | 36.01 s |
| NavigationTests.EveryMode_RunsMenuToResultsAndBack(Foundry) | Passed | 36.19 s |
| NavigationTests.GameRoot_StaysSingle_AcrossScenes | Passed | 0.95 s |
| NavigationTests.Menu_ShowsTheCity_AndItsPanelsWork | Passed | 14.48 s |
| NavigationTests.Multiplayer_OpensTheMatches_AndDifficultyIsRemembered | Passed | 3.07 s |
| NavigationTests.Pause_StopsTime_AndResumeRestoresIt(RealWorldAR) | Passed | 2.23 s |
| NavigationTests.Pause_StopsTime_AndResumeRestoresIt(Foundry) | Passed | 2.28 s |
| NavigationTests.PlayAgain_StartsFreshSession | Passed | 3.09 s |
| NavigationTests.Settings_ReallyChangeTheGame_AndAreKept | Passed | 3.16 s |
| NavigationTests.Shop_And_Loadout_ChangeWhatThePlayerCarries | Passed | 4.55 s |
| SoloModeTests.AFight_PaysXpAndCredits_AndRecordsEveryShot(True) | Passed | 2.92 s |
| SoloModeTests.AFight_PaysXpAndCredits_AndRecordsEveryShot(False) | Passed | 2.90 s |
| SoloModeTests.Boss_HasThreePhases_AndItsCoreHurtsMost(RealWorldAR) | Passed | 3.82 s |
| SoloModeTests.Boss_HasThreePhases_AndItsCoreHurtsMost(Foundry) | Passed | 4.21 s |
| SoloModeTests.CameraRefused_TheModeContinuesInTheFoundry | Passed | 1.55 s |
| SoloModeTests.DataRecovery_ByScanning_AndByWalking(RealWorldAR) | Passed | 4.42 s |
| SoloModeTests.DataRecovery_ByScanning_AndByWalking(Foundry) | Passed | 4.62 s |
| SoloModeTests.Drill_CountsAccuracy_NeverHurts_AndEarnsNothing(RealWorldAR) | Passed | 6.40 s |
| SoloModeTests.Drill_CountsAccuracy_NeverHurts_AndEarnsNothing(Foundry) | Passed | 6.54 s |
| SoloModeTests.EndingAMissionEarly_ShowsWhatHappened_AndEarnsNothing | Passed | 1.55 s |
| SoloModeTests.EveryCore_CanBeSeen_Reached_AndScanned(RealWorldAR) | Passed | 1.91 s |
| SoloModeTests.EveryCore_CanBeSeen_Reached_AndScanned(Foundry) | Passed | 1.89 s |
| SoloModeTests.EveryFight_HasOneButton(RealWorldAR) | Passed | 4.72 s |
| SoloModeTests.EveryFight_HasOneButton(Foundry) | Passed | 4.51 s |
| SoloModeTests.Foundry_IsPlayable_FromFirstWaveToTheWarden | Passed | 4.70 s |
| SoloModeTests.FreePractice_RunsUntilThePlayerStops_AndStillShowsResults | Passed | 2.69 s |
| SoloModeTests.HoldTheLine_EndsWhenTheTimeIsUp(RealWorldAR) | Passed | 8.16 s |
| SoloModeTests.HoldTheLine_EndsWhenTheTimeIsUp(Foundry) | Passed | 8.23 s |
| SoloModeTests.Mission_IsLostWhenTimeRunsOut | Passed | 2.69 s |
| SoloModeTests.NoRobotGetsStuckBehindCover(Chaser,RealWorldAR) | Passed | 1.02 s |
| SoloModeTests.NoRobotGetsStuckBehindCover(Chaser,Foundry) | Passed | 1.10 s |
| SoloModeTests.NoRobotGetsStuckBehindCover(Shooter,RealWorldAR) | Passed | 1.01 s |
| SoloModeTests.NoRobotGetsStuckBehindCover(Shooter,Foundry) | Passed | 1.06 s |
| SoloModeTests.NoRobotGetsStuckBehindCover(Boss,RealWorldAR) | Passed | 1.02 s |
| SoloModeTests.NoRobotGetsStuckBehindCover(Boss,Foundry) | Passed | 1.06 s |
| SoloModeTests.RealShots_HurtTheBoss_AndItsOpenCoreSixTimesAsMuch(RealWorldAR) | Passed | 1.05 s |
| SoloModeTests.RealShots_HurtTheBoss_AndItsOpenCoreSixTimesAsMuch(Foundry) | Passed | 1.08 s |
| SoloModeTests.Sabotage_IsWonByShootingEveryReactor(RealWorldAR) | Passed | 4.78 s |
| SoloModeTests.Sabotage_IsWonByShootingEveryReactor(Foundry) | Passed | 4.35 s |
| SoloModeTests.Sabotage_WinsWithTheLastReactor_AndNotBefore(RealWorldAR) | Passed | 2.88 s |
| SoloModeTests.Sabotage_WinsWithTheLastReactor_AndNotBefore(Foundry) | Passed | 2.86 s |
| SoloModeTests.SurvivalWarden_HasNoArmour | Passed | 1.67 s |
| SoloModeTests.SwitchingWeapons_SoundsLikeASwitch_NotAReload | Passed | 0.89 s |
| SoloModeTests.TheHardestFights_CanBeWon("Warden Prime",RealWorldAR) | Passed | 3.08 s |
| SoloModeTests.TheHardestFights_CanBeWon("Warden Prime",Foundry) | Passed | 3.18 s |
| SoloModeTests.TheHardestFights_CanBeWon("Full Survival",RealWorldAR) | Passed | 6.76 s |
| SoloModeTests.TheHardestFights_CanBeWon("Full Survival",Foundry) | Passed | 7.00 s |
| SoloModeTests.TheHardestFights_CanBeWon("Champion",RealWorldAR) | Passed | 3.22 s |
| SoloModeTests.TheHardestFights_CanBeWon("Champion",Foundry) | Passed | 3.22 s |
| SoloModeTests.TheHardestFights_CanBeWon("Elimination",RealWorldAR) | Passed | 3.05 s |
| SoloModeTests.TheHardestFights_CanBeWon("Elimination",Foundry) | Passed | 3.10 s |
| SoloModeTests.TheHardestFights_CanBeWon("Free-for-All",RealWorldAR) | Passed | 2.96 s |
| SoloModeTests.TheHardestFights_CanBeWon("Free-for-All",Foundry) | Passed | 2.94 s |
| SoloModeTests.WithoutAr_TheModeContinuesInTheFoundry | Passed | 1.54 s |
| SpawnSafetyTests.EveryPlaceForARobotOrObjective_CanBeReachedOnFoot(RealWorldAR) | Passed | 0.93 s |
| SpawnSafetyTests.EveryPlaceForARobotOrObjective_CanBeReachedOnFoot(Foundry) | Passed | 1.00 s |
| SpawnSafetyTests.InAr_NothingAppearsBehindAWall_InFurniture_OutsideTheArena_OrNearThePlayer | Passed | 0.93 s |
| SpawnSafetyTests.TheRealControls_WalkTheSameWay_AndStopAtWalls | Passed | 4.95 s |
| SpawnSafetyTests.TheTestPlayer_WalksAroundObstacles_AndKnowsWhatItCannotReach | Passed | 0.91 s |
| SpawnSafetyTests.WithoutRoom_TheWaveWaits_AndUsesTheFirstFreePlace(RealWorldAR) | Passed | 0.90 s |
| SpawnSafetyTests.WithoutRoom_TheWaveWaits_AndUsesTheFirstFreePlace(Foundry) | Passed | 0.90 s |
