using System;
using Server;
using System.Collections;
using Server.Misc;
using Server.Network;
using Server.Commands;
using Server.Commands.Generic;
using Server.Mobiles;
using Server.Accounting;
using Server.Regions;
using Server.Targeting;
using System.Collections.Generic;
using Server.Items;
using Server.Spells.Fifth;
using Server.Diagnostics;
using Knives.TownHouses;

namespace Server.Misc
{
    class MyServerSettings
    {
                public enum ChestLockDifficultyType
                {
                        HiddenChest,
                        SpawnedChest
                }

		public static void Configure()
		{
			DiagnosticConsole.LagOutputEnabled = EnableLagConsoleDiagnostics();
		}

		public static bool EnableLagConsoleDiagnostics()
		{
			// Set true to show live [Lag] diagnostics in the server console.
			return PannelloConfig.Bool( "EnableLagConsoleDiagnostics", false ); // regolabile dal pannello
		}

		public static string ServerName()
		{
			// THE NAME OF YOUR SERVER
			// DON'T MAKE THE NAME LONGER THAN THE CHARACTERS BELOW OR IT GETS CUT OFF
			return PannelloConfig.Str( "ServerName", "Ultima Adventures" ); // regolabile dal pannello
		}

		public static string FilesPath()
		{
			// THE SERVER REQUIRES SOME CLIENT FILES TO FUNCTION
			// THESE REQUIRED FILES SHOULD BE INCLUDED IN THE "Files" FOLDER OF THE PACKAGE
			// SET THE BELOW PATH TO WHERE THIS FOLDER IS LOCATED

			// return @"C:\Ultima-Adventures\Files";
            return @"./Files";
		}

		public static bool AllowSaveFunction()
		{
			// THIS ALLOWS PLAYERS TO SAVE THE SERVER WITH THE [save COMMAND AND THAT COMMAND IS THEN LISTED IN THEIR HELP SECTION
			// WARNING: MUTLTIPLE SAVE COMMANDS, HAPPENING AT ONCE, CAN CORRUPT THE SAVED GAME FILES
			// THIS IS RECOMMENDED FOR SINGLE PLAYER GAMES...WHERE YOU PERHAPS SET THE ServerSaveMinutes TO A REALLY HIGH VALUE TO AVOID INTERFERENCE
			// IF YOU PLAY THIS GAME ON A PORTABLE USB DRIVE, SERVER SAVE TIMES CAN BE UP TO 60 SECONDS SO TURNING OFF THE AUTO SAVE
			// AND USING THIS OPTION CAN AVOID THE SUDDEN WAIT TIMES FOR SAVES IN THOSE SCENARIOS AS THE PLAYER CAN CHOOSE WHEN TO DO IT
			return PannelloConfig.Bool( "AllowSaveFunction", false ); // regolabile dal pannello
		}

		public static bool ClientVersion()
		{
			return PannelloConfig.Bool( "ClientVersion", true ); // regolabile dal pannello
		}

		public static double ServerSaveMinutes() // HOW MANY MINUTES BETWEEN AUTOMATIC SERVER SAVES
		{
			return PannelloConfig.Double( "ServerSaveMinutes", 20.0 ); // regolabile dal pannello
		}

		private static double m_HarvestRespawnMinutes = 120.0; // GLOBAL GATHERING RESOURCE RESPAWN TIME INSIDE GUARDED/TOWN/VILLAGE REGIONS; 0 USES DEFINITION/REGION SETTINGS

		public static double HarvestRespawnMinutes()
		{
			return m_HarvestRespawnMinutes;
		}

		public static bool SaveOnCharacterLogout()
		{
			// THIS IS HELPFUL IN SINGLE PLAYER MODE, WHERE THE GAME WILL SAVE AS SOON AS YOU LOG OUT YOUR CHARACTER
			return PannelloConfig.Bool( "SaveOnCharacterLogout", false ); // regolabile dal pannello
		}

		public static bool PersistentBlackjack()
		{
			// IF YOU HAVE CUSTOM SETTINGS FOR YOUR BLACKJACK TABLES
			// THEN SETTING THIS TO true WILL KEEP YOUR TABLES IN PLACE
			// EVEN AFTER YOU DO A [buildworld COMMAND
			return PannelloConfig.Bool( "PersistentBlackjack", true ); // regolabile dal pannello
		}

		public static bool OpenBasements()
		{
			return PannelloConfig.Bool( "OpenBasements", true ); // regolabile dal pannello
		}

		public static int FloorTrapTrigger()
		{
			// THERE ARE MANY HIDDEN TRAPS ON THE FLOOR. THE VALUE BELOW IS THE PERCENT
			// CHANCE THAT A PLAYER WALKING OVER ONE AUTOMATICALLY *AVOIDS* IT
			// (see HiddenTrap.CheckTrapAvoidance): 0 = TRAPS ALWAYS GET A CHANCE TO
			// TRIGGER, 100 = THEY NEVER TRIGGER.
			return PannelloConfig.Int( "FloorTrapTrigger", 35 ); // regolabile dal pannello
		}

		public static int GetUnidentifiedChance()
		{
			// CHANCE THAT ITEMS ARE UNIDENTIFIED
			// IF YOU SET THIS VERY LOW, THEN ITEM IDENTIFICATION STARTS TO BECOME A USELESS SKILL
			return PannelloConfig.Int( "GetUnidentifiedChance", 40 ); // regolabile dal pannello
		}

		public static bool NoMacroing()
		{
			// SOME SKILLS ARE MEANT TO BE WORKED ACTIVELY BY THE PLAYER
			// THIS SETS THE TONE FOR GAME DIFFICULTY AND CHARACTER DEVELOPMENT
			// SETTING THE BELOW TO FALSE WILL IGNORE THIS FEATURE OF THE GAME
			return PannelloConfig.Bool( "NoMacroing", false ); // regolabile dal pannello
		}

		public static int GetTimeBetweenQuests()
		{
			return PannelloConfig.Int( "GetTimeBetweenQuests", 1 ); // regolabile dal pannello // MINUTES
		}

		public static int GetTimeBetweenArtifactQuests()
		{
			return PannelloConfig.Int( "GetTimeBetweenArtifactQuests", 2880 ); // regolabile dal pannello // MINUTES
		}

		public static int GetGoldCutRate() 
		{
			return GetGoldCutRate(null, null);
		}

                public static int GetGoldCutRate( Mobile m, Item i )
                {
                        // THIS AFFECTS MONEY ELEMENTS SUCH AS...
                        // MONSTER DROPS
                        // CHEST DROPS
			// CARGO
			// MUSEUM SEARCHES
			// SHOPPE PROFITS
			// SOME QUESTS


				bool evilloc = false;

				if (m != null && m.Map != null)
				{
					if ( m.Map == Map.Ilshenar && m.X <= 1007 && m.Y <= 1280) // darkmoor
						evilloc = true;

					Region reg = Region.Find( m.Location, m.Map );
					if ( reg.IsPartOf( typeof( NecromancerRegion ) ) || reg.IsPartOf( typeof(UmbraRegion) ) || (Server.Misc.Worlds.GetRegionName( m.Map, m.Location ) == "The Pit") )
						evilloc = true;
				}

				if (i != null && i.Map != null)
				{
					if ( i.Map == Map.Ilshenar && i.X <= 1007 && i.Y <= 1280) // darkmoor
						evilloc = true;
					Region reg = Region.Find( i.Location, i.Map );
					if ( reg.IsPartOf( typeof( NecromancerRegion ) ) || reg.IsPartOf( typeof(UmbraRegion) ) || (Server.Misc.Worlds.GetRegionName( i.Map, i.Location ) == "The Pit") )
						evilloc = true;	
				}
				
				// Quota d'oro ricevuta, legata all'Equilibrio del mondo.
				// Prima, per una divisione tra interi, valeva sempre 55% (zone normali) e 20% (zone malvagie).
				// Ora quei valori sono il punto neutro e l'Equilibrio li sposta di +/- BalanceGoldSwing():
				// mondo buono = più oro nelle zone normali, mondo malvagio = più oro nelle zone malvagie.
				double tilt = BalanceTilt(); // -1 mondo buono ... +1 mondo malvagio
				int cut;
				if ( evilloc )
					cut = (int)Math.Round( 20 + BalanceGoldSwing() * tilt );
				else
					cut = (int)Math.Round( 55 - BalanceGoldSwing() * tilt );
				if ( cut < 5 ) cut = 5;

                                if (AdventuresFunctions.IsPuritain((object)m))
                                        cut /= 2;

                                return cut;

                }

                // CONTROLS WHETHER CURSED CREATURE VARIANTS CAN APPEAR IN THE LAND OF SOSARIA (TRAMMEL)
                public static bool CursedVariantsInSosaria()
                {
                        return PannelloConfig.Bool( "CursedVariantsInSosaria", false ); // regolabile dal pannello
                }

                // CONTROLS WHETHER CURSED CREATURE VARIANTS CAN APPEAR IN THE LAND OF LODORIA (FELUCCA)
                public static bool CursedVariantsInLodoria()
                {
                        return PannelloConfig.Bool( "CursedVariantsInLodoria", false ); // regolabile dal pannello
                }

                // CONTROLS WHETHER CURSED CREATURE VARIANTS CAN APPEAR IN DARKMOOR (ILSHENAR)
                public static bool CursedVariantsInDarkMoor()
                {
                        return PannelloConfig.Bool( "CursedVariantsInDarkMoor", false ); // regolabile dal pannello
                }

                // CONTROLS WHETHER CURSED CREATURE VARIANTS CAN APPEAR ON THE SERPENT ISLAND (MALAS)
                public static bool CursedVariantsInSerpentIsland()
                {
                        return PannelloConfig.Bool( "CursedVariantsInSerpentIsland", true ); // regolabile dal pannello
                }

                // CONTROLS WHETHER CURSED CREATURE VARIANTS CAN APPEAR IN THE ISLES OF DREAD (TOKUNO)
                public static bool CursedVariantsInIslesOfDread()
                {
                        return PannelloConfig.Bool( "CursedVariantsInIslesOfDread", true ); // regolabile dal pannello
                }

                // CONTROLS WHETHER CURSED CREATURE VARIANTS CAN APPEAR IN THE SAVAGED EMPIRE (TERMUR)
                public static bool CursedVariantsInSavagedEmpire()
                {
                        return PannelloConfig.Bool( "CursedVariantsInSavagedEmpire", false ); // regolabile dal pannello
                }

                // CONTROLS WHETHER CURSED CREATURE VARIANTS CAN APPEAR IN THE MIDLANDS (CUSTOM MAP)
                public static bool CursedVariantsInMidlands()
                {
                        return PannelloConfig.Bool( "CursedVariantsInMidlands", false ); // regolabile dal pannello
                }

                // CONTROLS WHETHER CURSED CREATURE VARIANTS CAN APPEAR IN THE UNDERWORLD (CUSTOM MAP)
                public static bool CursedVariantsInUnderworld()
                {
                        return PannelloConfig.Bool( "CursedVariantsInUnderworld", false ); // regolabile dal pannello
                }

                // CONTROLS WHETHER CURSED CREATURE VARIANTS CAN APPEAR ON GAIA (CUSTOM MAP)
                public static bool CursedVariantsInGaia()
                {
                        return PannelloConfig.Bool( "CursedVariantsInGaia", false ); // regolabile dal pannello
                }

                // CONTROLS WHETHER CURSED CREATURE VARIANTS CAN APPEAR IN ASZUNA (CUSTOM MAP)
                public static bool CursedVariantsInAszuna()
                {
                        return PannelloConfig.Bool( "CursedVariantsInAszuna", false ); // regolabile dal pannello
                }

                public static bool CursedVariantFacetEnabled( Map map, Point3D location )
                {
                        if ( map == null )
                                return false;

                        bool? enabled = null;

                        Region reg = null;

                        try
                        {
                                reg = Region.Find( location, map );
                        }
                        catch
                        {
                                reg = null;
                        }

                        Point3D point = location;

                        if ( point == Point3D.Zero && reg != null )
                                point = reg.GoLocation;

                        string world = Worlds.GetMyWorld( map, point, point.X, point.Y );

                        if ( world != null )
                        {
                                if ( string.Equals( world, "the Land of Sosaria", StringComparison.OrdinalIgnoreCase ) || string.Equals( world, "the Land of Ambrosia", StringComparison.OrdinalIgnoreCase ) || string.Equals( world, "the Island of Umber Veil", StringComparison.OrdinalIgnoreCase ) )
                                        enabled = CursedVariantsInSosaria();
                                else if ( string.Equals( world, "the Land of Lodoria", StringComparison.OrdinalIgnoreCase ) )
                                        enabled = CursedVariantsInLodoria();
                                else if ( string.Equals( world, "DarkMoor", StringComparison.OrdinalIgnoreCase ) )
                                        enabled = CursedVariantsInDarkMoor();
                                else if ( string.Equals( world, "the Serpent Island", StringComparison.OrdinalIgnoreCase ) || string.Equals( world, "the Moon of Luna", StringComparison.OrdinalIgnoreCase ) || string.Equals( world, "the Bottle World of Kuldar", StringComparison.OrdinalIgnoreCase ) )
                                        enabled = CursedVariantsInSerpentIsland();
                                else if ( string.Equals( world, "the Isles of Dread", StringComparison.OrdinalIgnoreCase ) )
                                        enabled = CursedVariantsInIslesOfDread();
                                else if ( string.Equals( world, "the Savaged Empire", StringComparison.OrdinalIgnoreCase ) )
                                        enabled = CursedVariantsInSavagedEmpire();
                                else if ( string.Equals( world, "the Midlands", StringComparison.OrdinalIgnoreCase ) )
                                        enabled = CursedVariantsInMidlands();
                                else if ( string.Equals( world, "the Underworld", StringComparison.OrdinalIgnoreCase ) )
                                        enabled = CursedVariantsInUnderworld();
                                else if ( string.Equals( world, "Gaia", StringComparison.OrdinalIgnoreCase ) )
                                        enabled = CursedVariantsInGaia();
                                else if ( string.Equals( world, "Aszuna", StringComparison.OrdinalIgnoreCase ) )
                                        enabled = CursedVariantsInAszuna();
                        }

                        if ( enabled.HasValue )
                                return enabled.Value;

                        if ( map == Map.Trammel )
                                return CursedVariantsInSosaria();
                        else if ( map == Map.Felucca )
                                return CursedVariantsInLodoria();
                        else if ( map == Map.Ilshenar )
                                return CursedVariantsInDarkMoor();
                        else if ( map == Map.Malas )
                                return CursedVariantsInSerpentIsland();
                        else if ( map == Map.Tokuno )
                                return CursedVariantsInIslesOfDread();
                        else if ( map == Map.TerMur )
                                return CursedVariantsInSavagedEmpire();
                        else if ( map == Map.Midland )
                                return CursedVariantsInMidlands();
                        else if ( map == Map.Underground )
                                return CursedVariantsInUnderworld();
                        else if ( map == Map.Gaia )
                                return CursedVariantsInGaia();
                        else if ( map == Map.Aszuna )
                                return CursedVariantsInAszuna();

                        return false;
                }

		public static bool CreaturesDetectHidden()
		{
			// IF TRUE, ALL CREATURES WILL HAVE SOME FORM OF DETECT HIDDEN SKILL
			// THAT IS BASED ON THEIR CREATURE LEVEL. THIS MAKES THE STEALTHY
			// THIEVES HAVE MORE OF A CHALLENGE WHEN THEY ARE TOMB RAIDING
			return PannelloConfig.Bool( "CreaturesDetectHidden", true ); // regolabile dal pannello
		}

		public static bool NoMountsInCertainRegions()
		{
			// PLAYER MOUNTS GET STABLED WHEN THEY GO IN CERTAIN AREAS LIKE DUNGEONS OR CAVES
			// THEY WILL REMOUNT THEM WHEN THEY LEAVE THESE AREAS
			// SET TO false IF YOU DO NOT WANT TO LIMIT WHERE THEY TAKE MOUNTS
			// KEEP IN MIND THAT HAVING NO MOUNTS IN DUNGEONS DOES INCREASE THE DIFFICULTY
			return PannelloConfig.Bool( "NoMountsInCertainRegions", true ); // regolabile dal pannello
		}

		public static bool AllowAlienChoice()
		{
			// THERE IS A PLAY STYLE WHERE ONE CAN CHOOSE TO ENTER A TRANSPORTER AND BE A CHARACTER THAT CRASHD
			// HERE FROM ANOTHER WORLD. THIS GIVES THEM THE ABILITY TO GRANDMASTER 40 SKILLS BUT THEY BEGIN THE
			// THE GAME WITH NO GOLD OR ANY SKILLS. THEY WILL ALSO SUFFER:
			// 4X GUILD FEES
			// 3X RESURRECTION FEES
			// SUFFER DOUBLE STAT/FAME/KARMA/SKILL LOSS ON DEATH WITH NO TRIBUTE
			// SUFFER NORMAL STAT/FAME/KARMA/SKILL LOSS ON DEATH WITH TRIBUTE
			return PannelloConfig.Bool( "AllowAlienChoice", false ); // regolabile dal pannello
		}

                public static bool AnnounceTrapSaves()
                {
                        // IF SET TO TRUE, THEN CHARACTERS WILL HAVE AN ANNOUNCEMENT WHEN THEY MAKE A SAVING THROW
                        // AGAINST A PARTICULAR HIDDEN FLOOR TRAP. OTHERWISE, THEY WILL NEVER KNOW THEY AVOIDED IT.
                        return PannelloConfig.Bool( "AnnounceTrapSaves", true ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyDefault()
                {
                        // BASE MULTIPLIER APPLIED TO LOCK LEVELS FOR HIDDEN CHESTS WHEN NO SPECIFIC SETTING IS FOUND
                        return PannelloConfig.Double( "HiddenChestDifficultyDefault", 1.25 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultySosaria()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultySosaria", 1.25 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyMoonOfLuna()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyMoonOfLuna", 1.30 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyAmbrosia()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyAmbrosia", 1.35 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyUmberVeil()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyUmberVeil", 1.30 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyBottleWorldOfKuldar()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyBottleWorldOfKuldar", 1.40 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyLodoria()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyLodoria", 1.40 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyDarkMoor()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyDarkMoor", 1.45 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultySerpentIsland()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultySerpentIsland", 1.40 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyIslesOfDread()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyIslesOfDread", 1.35 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultySavagedEmpire()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultySavagedEmpire", 1.40 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyUnderworld()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyUnderworld", 1.50 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyMidlands()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyMidlands", 1.40 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyGaia()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyGaia", 1.30 ); // regolabile dal pannello
                }

                public static double HiddenChestDifficultyAszuna()
                {
                        return PannelloConfig.Double( "HiddenChestDifficultyAszuna", 1.35 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyDefault()
                {
                        // BASE MULTIPLIER APPLIED TO LOCK LEVELS FOR SPAWNER CHESTS WHEN NO SPECIFIC SETTING IS FOUND
                        return PannelloConfig.Double( "SpawnedChestDifficultyDefault", 1.20 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultySosaria()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultySosaria", 1.20 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyMoonOfLuna()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyMoonOfLuna", 1.25 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyAmbrosia()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyAmbrosia", 1.25 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyUmberVeil()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyUmberVeil", 1.25 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyBottleWorldOfKuldar()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyBottleWorldOfKuldar", 1.30 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyLodoria()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyLodoria", 1.35 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyDarkMoor()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyDarkMoor", 1.40 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultySerpentIsland()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultySerpentIsland", 1.30 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyIslesOfDread()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyIslesOfDread", 1.25 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultySavagedEmpire()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultySavagedEmpire", 1.35 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyUnderworld()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyUnderworld", 1.45 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyMidlands()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyMidlands", 1.35 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyGaia()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyGaia", 1.25 ); // regolabile dal pannello
                }

                public static double SpawnedChestDifficultyAszuna()
                {
                        return PannelloConfig.Double( "SpawnedChestDifficultyAszuna", 1.30 ); // regolabile dal pannello
                }

                private static bool WorldEquals( string world, string match )
                {
                        return !string.IsNullOrEmpty( world ) && string.Equals( world, match, StringComparison.OrdinalIgnoreCase );
                }

                private static double GetHiddenChestDifficultyForWorld( string world, Map map )
                {
                        if ( !string.IsNullOrEmpty( world ) )
                        {
                                if ( WorldEquals( world, "the Land of Sosaria" ) || WorldEquals( world, "the Town of Skara Brae" ) )
                                        return HiddenChestDifficultySosaria();
                                if ( WorldEquals( world, "the Moon of Luna" ) )
                                        return HiddenChestDifficultyMoonOfLuna();
                                if ( WorldEquals( world, "the Land of Ambrosia" ) )
                                        return HiddenChestDifficultyAmbrosia();
                                if ( WorldEquals( world, "the Island of Umber Veil" ) )
                                        return HiddenChestDifficultyUmberVeil();
                                if ( WorldEquals( world, "the Bottle World of Kuldar" ) )
                                        return HiddenChestDifficultyBottleWorldOfKuldar();
                                if ( WorldEquals( world, "the Land of Lodoria" ) )
                                        return HiddenChestDifficultyLodoria();
                                if ( WorldEquals( world, "DarkMoor" ) )
                                        return HiddenChestDifficultyDarkMoor();
                                if ( WorldEquals( world, "the Serpent Island" ) )
                                        return HiddenChestDifficultySerpentIsland();
                                if ( WorldEquals( world, "the Isles of Dread" ) )
                                        return HiddenChestDifficultyIslesOfDread();
                                if ( WorldEquals( world, "the Savaged Empire" ) )
                                        return HiddenChestDifficultySavagedEmpire();
                                if ( WorldEquals( world, "the Underworld" ) )
                                        return HiddenChestDifficultyUnderworld();
                                if ( WorldEquals( world, "the Midlands" ) )
                                        return HiddenChestDifficultyMidlands();
                                if ( WorldEquals( world, "Gaia" ) )
                                        return HiddenChestDifficultyGaia();
                                if ( WorldEquals( world, "Aszuna" ) )
                                        return HiddenChestDifficultyAszuna();
                        }

                        if ( map == Map.Trammel )
                                return HiddenChestDifficultySosaria();
                        else if ( map == Map.Felucca )
                                return HiddenChestDifficultyLodoria();
                        else if ( map == Map.Ilshenar )
                                return HiddenChestDifficultyDarkMoor();
                        else if ( map == Map.Malas )
                                return HiddenChestDifficultySerpentIsland();
                        else if ( map == Map.Tokuno )
                                return HiddenChestDifficultyIslesOfDread();
                        else if ( map == Map.TerMur )
                                return HiddenChestDifficultySavagedEmpire();
                        else if ( map == Map.Midland )
                                return HiddenChestDifficultyMidlands();
                        else if ( map == Map.Underground )
                                return HiddenChestDifficultyUnderworld();
                        else if ( map == Map.Gaia )
                                return HiddenChestDifficultyGaia();
                        else if ( map == Map.Aszuna )
                                return HiddenChestDifficultyAszuna();

                        return HiddenChestDifficultyDefault();
                }

                private static double GetSpawnedChestDifficultyForWorld( string world, Map map )
                {
                        if ( !string.IsNullOrEmpty( world ) )
                        {
                                if ( WorldEquals( world, "the Land of Sosaria" ) || WorldEquals( world, "the Town of Skara Brae" ) )
                                        return SpawnedChestDifficultySosaria();
                                if ( WorldEquals( world, "the Moon of Luna" ) )
                                        return SpawnedChestDifficultyMoonOfLuna();
                                if ( WorldEquals( world, "the Land of Ambrosia" ) )
                                        return SpawnedChestDifficultyAmbrosia();
                                if ( WorldEquals( world, "the Island of Umber Veil" ) )
                                        return SpawnedChestDifficultyUmberVeil();
                                if ( WorldEquals( world, "the Bottle World of Kuldar" ) )
                                        return SpawnedChestDifficultyBottleWorldOfKuldar();
                                if ( WorldEquals( world, "the Land of Lodoria" ) )
                                        return SpawnedChestDifficultyLodoria();
                                if ( WorldEquals( world, "DarkMoor" ) )
                                        return SpawnedChestDifficultyDarkMoor();
                                if ( WorldEquals( world, "the Serpent Island" ) )
                                        return SpawnedChestDifficultySerpentIsland();
                                if ( WorldEquals( world, "the Isles of Dread" ) )
                                        return SpawnedChestDifficultyIslesOfDread();
                                if ( WorldEquals( world, "the Savaged Empire" ) )
                                        return SpawnedChestDifficultySavagedEmpire();
                                if ( WorldEquals( world, "the Underworld" ) )
                                        return SpawnedChestDifficultyUnderworld();
                                if ( WorldEquals( world, "the Midlands" ) )
                                        return SpawnedChestDifficultyMidlands();
                                if ( WorldEquals( world, "Gaia" ) )
                                        return SpawnedChestDifficultyGaia();
                                if ( WorldEquals( world, "Aszuna" ) )
                                        return SpawnedChestDifficultyAszuna();
                        }

                        if ( map == Map.Trammel )
                                return SpawnedChestDifficultySosaria();
                        else if ( map == Map.Felucca )
                                return SpawnedChestDifficultyLodoria();
                        else if ( map == Map.Ilshenar )
                                return SpawnedChestDifficultyDarkMoor();
                        else if ( map == Map.Malas )
                                return SpawnedChestDifficultySerpentIsland();
                        else if ( map == Map.Tokuno )
                                return SpawnedChestDifficultyIslesOfDread();
                        else if ( map == Map.TerMur )
                                return SpawnedChestDifficultySavagedEmpire();
                        else if ( map == Map.Midland )
                                return SpawnedChestDifficultyMidlands();
                        else if ( map == Map.Underground )
                                return SpawnedChestDifficultyUnderworld();
                        else if ( map == Map.Gaia )
                                return SpawnedChestDifficultyGaia();
                        else if ( map == Map.Aszuna )
                                return SpawnedChestDifficultyAszuna();

                        return SpawnedChestDifficultyDefault();
                }

                public static double GetChestLockDifficultyMultiplier( Map map, Point3D location, ChestLockDifficultyType type )
                {
                        double defaultMultiplier = ( type == ChestLockDifficultyType.HiddenChest ) ? HiddenChestDifficultyDefault() : SpawnedChestDifficultyDefault();

                        if ( map == null || map == Map.Internal )
                                return defaultMultiplier;

                        Point3D point = location;

                        string world = Worlds.GetMyWorld( map, point, point.X, point.Y );

                        if ( type == ChestLockDifficultyType.HiddenChest )
                                return GetHiddenChestDifficultyForWorld( world, map );

                        return GetSpawnedChestDifficultyForWorld( world, map );
                }

                public static bool IdentifyItemsOnlyInPack()
                {
                        // IF SET TO TRUE, THEN CHARACTERS HAVE TO PUT UNIDENTIFIED ITEMS IN THEIR PACK TO IDENTIFY THEM
                        // IF SET TO FALSE, THEN CHARACTERS CAN IDENITIFY ITEMS THEY ARE ABLE TO DOUBLE CLICK
			// THIS OPTION IS ONLY PROVIDED IF YOU NEED THE SECURITY OF MULTI-PLAYER ENVIRONMENTS
			return PannelloConfig.Bool( "IdentifyItemsOnlyInPack", false ); // regolabile dal pannello
		}

		public static int SpellDamageIncreaseVsMonsters()
		{
			return PannelloConfig.Int( "SpellDamageIncreaseVsMonsters", 300 ); // regolabile dal pannello
		}

		public static int SpellDamageIncreaseVsPlayers()
		{
			return PannelloConfig.Int( "SpellDamageIncreaseVsPlayers", 100 ); // regolabile dal pannello
		}

		public static int SoulForceCap() {
			return PannelloConfig.Int( "SoulForceCap", 50000 ); // regolabile dal pannello
		}

		public static int SoulForceMin() {
			return PannelloConfig.Int( "SoulForceMin", 1000 ); // regolabile dal pannello
		}

		public static int FameCap() {
			return PannelloConfig.Int( "FameCap", 15000 ); // regolabile dal pannello
		}

		public static int StatBonusCap() {
			return PannelloConfig.Int( "StatBonusCap", 115 ); // regolabile dal pannello
		}

		public static int KarmaMax() {
			return PannelloConfig.Int( "KarmaMax", 15000 ); // regolabile dal pannello
		}

		public static int KarmaMin() {
			return PannelloConfig.Int( "KarmaMin", -15000 ); // regolabile dal pannello
		}

		public static int BardSongMinDurationCap() {
			return PannelloConfig.Int( "BardSongMinDurationCap", 5 ); // regolabile dal pannello
		}

		public static bool RunRoutinesAtStartup()
		{
			// THE SERVER HAS SOME SELF-CLEANING AND SELF-SUSTAINING SCRIPTS IT RUNS EVERY HOUR, 3 HOURS, & 24 HOURS
			// IF YOU RUN A 24x7 SERVER, YOU CAN SET THE BELOW TO false SINCE YOUR SERVER WILL RUN THESE AT THOSE TIMES
			// IF YOU PLAY SINGLE PLAYER, AND YOU TURN THE SERVER ON/OFF AS REQUIRED, THEN SET THIS TO true SO THESE ROUTINES AT LEAST RUN FOR YOU
			return PannelloConfig.Bool( "RunRoutinesAtStartup", true ); // regolabile dal pannello
		}

		public static int QuestRewardModifier(Mobile m, Item i)
		{
			// FOR ASSSASSIN, THIEF, FISHING, & STANDARD QUESTS
			// 100 PERCENT IS STANDARD

			int mod = 100; // PERCENT
			if (m != null)
				mod = GetGoldCutRate(m, null);
			
			else if (i != null)
				mod = GetGoldCutRate(null, i);

			if ( mod < 0 )
				mod = 0;

			return mod;
		}

		public static int PlayerLevelMod( int value, Mobile m )
		{
			// THIS MULTIPLIES AGAINST THE RAW STAT TO GIVE THE RETURNING HIT POINTS, MANA, OR STAMINA
			// SO SETTING THIS TO 2.0 WOULD GIVE THE CHARACTER HITS POINTS EQUAL TO THEIR STRENGTH x 2
			// THIS ALSO AFFECTS BENEFICIAL SPELLS AND POTIONS THAT RESTORE HEALTH, STAMINA, AND MANA

			double mod = 1.0;
				if ( m is PlayerMobile ){ mod = 1.25; } // ONLY CHANGE THIS VALUE

			value = (int)( value * mod );
				if ( value < 0 ){ value = 1; }

			return value;
		}

		public static int WyrmBody()
		{
			return PannelloConfig.Int( "WyrmBody", 723 ); // regolabile dal pannello // THIS IS WHAT WYRMS LOOK LIKE IN THE GAME...IF YOU WANT A DIFFERENT APPEARANCE THEN CHANGE THIS VALUE
		}

		public static void AdditionalHitPoints( BaseCreature bc, int DungeonDifficulty )
		{
			// THIS SECTION INCREASES THE HIT POINTS OF MONSTERS WITHOUT INCREASING THEIR OTHER ATTRIBUTES
			// CONSIDER USING THIS IF YOU WANT TO INCREASE MONSTER DIFFICULTY, AS INCREASING OTHER ATTRIBUTES
			// COULD LEAD TO MONSTERS THAT ARE IMPOSSIBLE TO BEAT.

			// IF YOU DO NOT WANT ANY HIT POINT INCREASES, THEN UNCOMMENT THE HitPercents LINE BELOW.

			// IF YOU WANT TO INCREASE THE HIT POINTS, THEN TWEAK THE SETTINGS BELOW. THERE ARE ONLY 0-4 DIFFICULTY LEVELS FOR DUNGEONS.
			// IF YOU INCREASE A CREATURE HIT POINTS, ANY BREATH/SPECIAL ATTACKS WILL CAUSE MORE DAMAGE WHEN THEY ARE AT FULL HEALTH.

			double HitPercents = 15;																			// LEVEL 0 & 1 DUNGEONS
			if ( DungeonDifficulty == 1 ){ HitPercents = Utility.RandomMinMax( 30, 50 )*0.01; }				// LEVEL 2 DUNGEONS
			else if ( DungeonDifficulty == 2 ){ HitPercents = Utility.RandomMinMax( 55, 85 )*0.01; }
			else if ( DungeonDifficulty == 3 ){ HitPercents = Utility.RandomMinMax( 90, 110 )*0.01; }		// LEVEL 3 DUNGEONS
			else if ( DungeonDifficulty > 3 ){ HitPercents = Utility.RandomMinMax( 115, 175 )*0.01; }			// LEVEL 4 DUNGEONS

			// Equilibrio: prima (divisione tra interi) i mostri malvagi avevano sempre x0.75 e quelli buoni x1.35.
			// Quei valori restano il punto neutro; l'Equilibrio li sposta di +/- BalanceMonsterSwing():
			// mondo malvagio = mostri malvagi più forti e buoni più deboli, e viceversa.
			if (((Mobile)bc).Karma < 0)
				HitPercents *= 0.75 * ( 1.0 - BalanceMonsterSwing() * BalanceTilt() );
			else if (((Mobile)bc).Karma > 0)
				HitPercents *= 1.35 * ( 1.0 + BalanceMonsterSwing() * BalanceTilt() );				

			// HitPercents = 0;	

			int hits = (int)(bc.HitsMax + (bc.HitsMax*HitPercents) );
			bc.SetHits( hits );
			bc.Hits = bc.HitsMax;
		}

		public static void LessHitPoints( BaseCreature bc, int DungeonDifficulty )
		{
			// THIS SECTION INCREASES THE HIT POINTS OF MONSTERS WITHOUT INCREASING THEIR OTHER ATTRIBUTES
			// CONSIDER USING THIS IF YOU WANT TO INCREASE MONSTER DIFFICULTY, AS INCREASING OTHER ATTRIBUTES
			// COULD LEAD TO MONSTERS THAT ARE IMPOSSIBLE TO BEAT.

			// IF YOU DO NOT WANT ANY HIT POINT INCREASES, THEN UNCOMMENT THE HitPercents LINE BELOW.

			// IF YOU WANT TO INCREASE THE HIT POINTS, THEN TWEAK THE SETTINGS BELOW. THERE ARE ONLY 0-4 DIFFICULTY LEVELS FOR DUNGEONS.
			// IF YOU INCREASE A CREATURE HIT POINTS, ANY BREATH/SPECIAL ATTACKS WILL CAUSE MORE DAMAGE WHEN THEY ARE AT FULL HEALTH.

			double HitPercents = 15;																			// LEVEL 0 & 1 DUNGEONS
			if ( DungeonDifficulty == 1 ){ HitPercents = Utility.RandomMinMax( 30, 50 )*0.01; }				// LEVEL 2 DUNGEONS
			else if ( DungeonDifficulty == 2 ){ HitPercents = Utility.RandomMinMax( 55, 85 )*0.01; }
			else if ( DungeonDifficulty == 3 ){ HitPercents = Utility.RandomMinMax( 90, 110 )*0.01; }		// LEVEL 3 DUNGEONS
			else if ( DungeonDifficulty > 3 ){ HitPercents = Utility.RandomMinMax( 115, 175 )*0.01; }			// LEVEL 4 DUNGEONS

			// Equilibrio: prima (divisione tra interi) i mostri malvagi avevano sempre x0.75 e quelli buoni x1.35.
			// Quei valori restano il punto neutro; l'Equilibrio li sposta di +/- BalanceMonsterSwing():
			// mondo malvagio = mostri malvagi più forti e buoni più deboli, e viceversa.
			if (((Mobile)bc).Karma < 0)
				HitPercents *= 0.75 * ( 1.0 - BalanceMonsterSwing() * BalanceTilt() );
			else if (((Mobile)bc).Karma > 0)
				HitPercents *= 1.35 * ( 1.0 + BalanceMonsterSwing() * BalanceTilt() );				

			// HitPercents = 0;	

			int hits = (int)(bc.HitsMax / (1+(HitPercents / 1.5)) );
			bc.SetHits( hits );
			bc.Hits = bc.HitsMax;
		}

		public static bool GoodVsEvil()
		{
			// THERE ARE CREATURES WITH PURPLE NAMES THAT FIGHT EVIL. THIS MEANS CRIMINALS, MURDERERS, OR THOSE WITH NEGATIVE KARMA
			// THEY WILL ATTACH OTHER PLAYER CHARACTER BUT SETTING THIS VALUE TO TRUE WILL ALSO HAVE THEM ATTACK EVIL MONSTERS THEY ARE NEAR
			// THOSE THAT ATTACK EVIL ATTACK THOSE WITH -2500 KARMA OR LOWER
			// IF YOU FIND THAT THESE GOODY-GOODY CREATURES ARE FIGHTING OTHER CREATURES TOO MUCH IN YOUR VIRTUAL WORLD, SET THIS TO FALSE
			// CREATURES THAT KILL EACH OTHER IN THESE SIMULATED CONFLICTS WILL HAVE THE CORPSES DELETE UPON DEATH SO PLAYERS DO NOT BENEFIT FROM FREE TREASURE
			// NO MATTER THIS SETTING, SUCH GOODY-GOODY CREATURES WILL ATTACK OTHER PLAYER CHARACTERS THAT FALL WITHIN THE CRITERIA NOTED
			return PannelloConfig.Bool( "GoodVsEvil", true ); // regolabile dal pannello
		}

		public static bool FastFriends( Mobile m )					// IF TRUE, FOLLOWERS WILL ATTEMPT TO STAY WITH YOU IF YOU ARE RUNNING FAST
		{															// OTHERWISE THEY HAVE THEIR OWN DEFAULT SPEEDS
			if ( m is BaseCreature && ((BaseCreature)m).ControlMaster != null ){ return true; } // THIS VALUE YOU WOULD CHANGE
			return true;
		}

		public static bool FriendsAvoidHeels() // IF true, FOLLOWERS WILL HAVE A MORE RANDOM PATTERN WHEN FOLLOWING YOU, INSTEAD OF ALWAYS STACKED ON TOP OF EACH OTHER
		{
			return PannelloConfig.Bool( "FriendsAvoidHeels", true ); // regolabile dal pannello
		}

		public static bool FriendsGuardFriends() // IF true, FOLLOWERS WILL NOT ONLY GUARD YOU...BUT ALSO YOUR OTHER FOLLOWERS AND ATTACK THOSE THAT YOUR GROUP ATTACKS
		{
			return PannelloConfig.Bool( "FriendsGuardFriends", true ); // regolabile dal pannello
		}

		public static int BoatDecay() // HOW MANY DAYS A BOAT WILL LAST BEFORE IT DECAYS, WHERE USING IT REFRESHES THE TIME
		{ 
			return PannelloConfig.Int( "BoatDecay", 30 ); // regolabile dal pannello
		}

		public static double HomeDecay() // HOW MANY DAYS A HOUSE WILL LAST BEFORE IT DECAYS, WHERE USING IT REFRESHES THE TIME
		{
			return PannelloConfig.Double( "HomeDecay", 60.0 ); // regolabile dal pannello
		}

		public static bool TownHousesDecay() // DO TOWN HOUSES DECAY IN YOUR GAME AT ALL?
		{
			return PannelloConfig.Bool( "TownHousesDecay", false ); // regolabile dal pannello
		}

		public static bool LawnsAllowed()
		{
			return PannelloConfig.Bool( "LawnsAllowed", true ); // regolabile dal pannello
		}

		public static bool HousesDecay(object house) // DO HOUSES DECAY IN YOUR GAME AT ALL?
		{
			if (house is TownHouse)
				return TownHousesDecay();
			
			return false;
		}

		public static int HousesPerAccount() // HOW MANY HOUSES CAN ONE ACCOUNT HAVE, WHERE -1 IS NOT LIMIT
		{
			return PannelloConfig.Int( "HousesPerAccount", -1 ); // regolabile dal pannello
		}

		public static bool EnableDungeonSoundEffects() // DO THE DUNGEONS HAVE RANDOM SOUND EFFECTS?
		{
			return PannelloConfig.Bool( "EnableDungeonSoundEffects", true ); // regolabile dal pannello	
		}
		
		public static bool EnableAmbientSoundEffects() // DO THE DUNGEONS HAVE RANDOM SOUND EFFECTS?
		{
			return PannelloConfig.Bool( "EnableAmbientSoundEffects", true ); // regolabile dal pannello	
		}
		// ******************************************************************************************************************************************
		// THE OPTIONS IN THIS SECTION ARE MEANT TO HELP SIMULATE AN ECOMONY IN THE WORLD WHERE VENDORS SELL AND/OR BUY SOME THINGS BUT NOT OTHERS.
		// THIS CHANGES ON A SCHEDULE AND THEN RANDOMIZES WHAT THEY BUY/SELL EACH TIME THE SCHEDULE TRIGGERS. SOME EXAMPLES OF THIS CONFIGURATION IS
		// A VENDOR IN BRITAIN MAY NOT WANT TO BUY YOUR LEATHER HIDES, BUT THE TANNER IN MONTOR JUST MIGHT SO YOUR CHARACTER MAY WANT TO MAKE THE
		// JOURNEY THERE. THERE ARE ALSO ITEMS THAT ARE MEANT TO BE HARD TO FIND (LIKE RUNEBOOKS) SO YOU MAY HAVE TO VISIT SEVERAL VILLAGES BEFORE
		// YOU FIND A VENDOR THAT SELLS ONE. AGAIN, THIS IS TO CULTIVATE WORLD TRAVEL AND EXPLORATION.

		public static bool SellChance() // CHANCE A VENDOR SELLS A REGULAR ITEM. SET "chance" HIGHER FOR MORE OFTEN
		{
			int chance = 50;	if ( chance >= Utility.RandomMinMax( 1, 100 ) ){ return true; }
			return false;
		}

		public static bool SellCommonChance() // CHANCE A VENDOR SELLS A REALLY COMMON ITEM. SET "chance" HIGHER FOR MORE OFTEN
		{
			int chance = 80;	if ( chance >= Utility.RandomMinMax( 1, 100 ) ){ return true; }
			return false;
		}

		public static bool SellRareChance() // CHANCE A VENDOR SELLS A RARE ITEM. SET "chance" HIGHER FOR MORE OFTEN
		{
			int chance = 25;	if ( chance >= Utility.RandomMinMax( 1, 100 ) ){ return true; }
			return false;
		}

		public static bool SellVeryRareChance() // CHANCE A VENDOR SELLS A VERY RARE ITEM. SET "chance" HIGHER FOR MORE OFTEN
		{
			int chance = 5;	if ( chance >= Utility.RandomMinMax( 1, 100 ) ){ return true; }
			return false;
		}

		public static bool BuyChance() // CHANCE A VENDOR BUYS A REGULAR ITEM. SET "chance" HIGHER FOR MORE OFTEN
		{
			int chance = 70;	if ( chance >= Utility.RandomMinMax( 1, 100 ) ){ return true; }
			return false;
		}

		public static bool BuyCommonChance() // CHANCE A VENDOR BUYS A COMMON ITEM. SET "chance" HIGHER FOR MORE OFTEN
		{
			int chance = 90;	if ( chance >= Utility.RandomMinMax( 1, 100 ) ){ return true; }
			return false;
		}

		public static bool BuyRareChance() // CHANCE A VENDOR BUYS A RARE ITEM. SET "chance" HIGHER FOR MORE OFTEN
		{
			int chance = 40;	if ( chance >= Utility.RandomMinMax( 1, 100 ) ){ return true; }
			return false;
		}
		public static bool BuyVeryRareChance() // CHANCE A VENDOR BUYS A RARE ITEM. SET "chance" HIGHER FOR MORE OFTEN
		{
			int chance = 5;	if ( chance >= Utility.RandomMinMax( 1, 100 ) ){ return true; }
			return false;
		}

		public static bool NewMounts() // If enabled, will keep the mount body and will be extended for more mounts later
		{
			return PannelloConfig.Bool( "NewMounts", true ); // regolabile dal pannello
		}
		
//final edits
// ******************************************************************************************************************************************
		
		public static bool buysellcontext() // do you want vendors to have clickable context menus for buy/sell? (comment one OR the other)
		{
			return PannelloConfig.Bool( "buysellcontext", true ); // regolabile dal pannello // QoL: menu contestuali Compra/Vendi sui mercanti attivi
		}

		// ---------------------------------------------------------------------
		// PROTEZIONE DEL PRINCIPIANTE (vedi Server Functions/Beginner/BeginnerProtection.cs)
		// Finché è attiva: alla morte niente perdita di oggetti, abilità, caratteristiche o fama;
		// trappole che distruggono/rubano oggetti rese innocue; niente maledizione di viaggio;
		// fame e sete calano più lentamente. Termina alla prima soglia raggiunta.
		// ---------------------------------------------------------------------
		// ---------------------------------------------------------------------
		// EQUILIBRIO DEL MONDO (AetherGlobe.BalanceLevel: 0 = tutto bene ... 100000 = tutto male)
		// ---------------------------------------------------------------------
		// ---------------------------------------------------------------------
		// RETE: indirizzo pubblico comunicato ai client che si collegano da Internet
		// (IP o nome DNS). null = rilevamento automatico. La porta è in SocketOptions.cs (2593).
		// I client della rete locale ricevono comunque l'indirizzo locale del server.
		// ---------------------------------------------------------------------
		public static string ServerPublicAddress()
		{
			// letto da Data/indirizzo-pubblico.txt (file locale, non incluso nel repository); assente = rilevamento automatico
			try
			{
				string f = System.IO.Path.Combine( Core.BaseDirectory, System.IO.Path.Combine( "Data", "indirizzo-pubblico.txt" ) );
				if ( System.IO.File.Exists( f ) )
				{
					string a = System.IO.File.ReadAllText( f ).Trim();
					if ( a.Length > 0 ) return a;
				}
			}
			catch { }
			return null;
		}

		public static double BalanceTilt() { double f = AetherGlobe.BalanceLevel / 100000.0; if ( f < 0 ) f = 0; if ( f > 1 ) f = 1; return ( f - 0.5 ) * 2.0; }
		public static double BalanceGoldSwing() { return PannelloConfig.Double( "BalanceGoldSwing", 10.0 ); }    // punti percentuali di oro in più/in meno agli estremi
		public static double BalanceMonsterSwing() { return PannelloConfig.Double( "BalanceMonsterSwing", 0.20 ); } // variazione relativa dei punti ferita dei mostri agli estremi

		public static bool BeginnerProtectionEnabled() { return PannelloConfig.Bool( "BeginnerProtectionEnabled", true ); }
		public static double BeginnerProtectionHours() { return PannelloConfig.Double( "BeginnerProtectionHours", 20.0 ); }      // ore di gioco del personaggio
		public static int BeginnerProtectionSkillPoints() { return PannelloConfig.Int( "BeginnerProtectionSkillPoints", 300 ); }   // punti abilità totali

		// ---------------------------------------------------------------------
		// PROGRESSIONE (vedi Server Functions/Beginner/Progression.cs e SkillCheck.cs)
		// ---------------------------------------------------------------------
		// Riposo: uscire dal gioco in un luogo sicuro (locanda, taverna, casa, giaciglio) accumula ispirazione
		public static bool RestedInspirationEnabled() { return PannelloConfig.Bool( "RestedInspirationEnabled", true ); }
		public static double RestMinutesPerInspirationMinute() { return PannelloConfig.Double( "RestMinutesPerInspirationMinute", 4.0 ); } // 4 min di riposo = 1 min di ispirazione
		public static double MaxInspirationMinutes() { return PannelloConfig.Double( "MaxInspirationMinutes", 120.0 ); }         // massimo accumulabile
		public static double InspirationGainMultiplier() { return PannelloConfig.Double( "InspirationGainMultiplier", 2.0 ); }       // probabilità di guadagno x2 mentre si è ispirati
		// Varietà: usare molte abilità diverse in poco tempo fa imparare più in fretta
		public static bool VarietyBonusEnabled() { return PannelloConfig.Bool( "VarietyBonusEnabled", true ); }
		public static double VarietyWindowMinutes() { return PannelloConfig.Double( "VarietyWindowMinutes", 30.0 ); }
		public static int VarietySkillsNeeded() { return PannelloConfig.Int( "VarietySkillsNeeded", 4 ); }
		public static double VarietyGainMultiplier() { return PannelloConfig.Double( "VarietyGainMultiplier", 1.25 ); }
		// Fascia 80-100 ammorbidita: probabilità che un guadagno conti davvero (prima 1/2, 1/3, 1/4, 1/5)
		public static bool SoftenHighSkillGains() { return PannelloConfig.Bool( "SoftenHighSkillGains", true ); }
		// Attesa fra due aumenti della stessa caratteristica (minuti; originale 15)
		public static double StatGainDelayMinutes() { return PannelloConfig.Double( "StatGainDelayMinutes", 10.0 ); }
		// I PNG maestri insegnano fino a questo valore (originale 42), al massimo metà della loro abilità
		public static double TrainerMaxSkill() { return PannelloConfig.Double( "TrainerMaxSkill", 50.0 ); }
		
		public static int decayrate() // note, itemdecay was disabled in this release.  if you want itemdecay, run runuo.exe.itemdecay instead and set the value here to the amount of time you want for item decay .  
		{
			return 1;
		}
		
		public static int skillcap() // This server can accomodate unlimited skillcap.  What should a NEW CHARACTER's skillcap be?
		{
			return PannelloConfig.Int( "skillcap", 25000 ); // regolabile dal pannello
		}
		
		public static int skillcapbarbaric() // Skill cap for Barbaric characters
		{
			return PannelloConfig.Int( "skillcapbarbaric", 100000 ); // regolabile dal pannello
		}

		public static int skillcapwanted() // Skill cap for Wanted characters
		{
			return PannelloConfig.Int( "skillcapwanted", 100000 ); // regolabile dal pannello
		}

		public static int skillcapalien() // Skill cap for Alien characters
		{
			return PannelloConfig.Int( "skillcapalien", 100000 ); // regolabile dal pannello
		}

		public static int newstatcap() // This server can accomodate unlimited statcap.  What should a NEW CHARACTER's statcap be?
		{
			return PannelloConfig.Int( "newstatcap", 250 ); // regolabile dal pannello
		}
		
		public static bool powerscrolllevel() // this sets whether you need to use a +5 powerscroll before using a +10, and +10 before using a +15, etc.
		{
			return PannelloConfig.Bool( "powerscrolllevel", true ); // regolabile dal pannello 
			//return false;
		}		
	
// Final added customizable caps for certain aos attributes
		public static int RegenHitsCap() 
		{
			return PannelloConfig.Int( "RegenHitsCap", 18 ); // regolabile dal pannello // This is equipment cap, not actual cap. See RegenRates.cs
		}	

		public static int RegenManaCap() 
		{
			return PannelloConfig.Int( "RegenManaCap", 18 ); // regolabile dal pannello // This is equipment cap, not actual cap. See RegenRates.cs
		}	

		public static int RegenStamCap() 
		{
			return PannelloConfig.Int( "RegenStamCap", 24 ); // regolabile dal pannello // This is equipment cap, not actual cap. See RegenRates.cs
		}	

		public static int SpellDamage() 
		{
			return PannelloConfig.Int( "SpellDamage", 300 ); // regolabile dal pannello
		}

		public static int ReflectDamageCap() {
			return PannelloConfig.Int( "ReflectDamageCap", 200 ); // regolabile dal pannello
		}

		public static int LowerReagentCostCap() {
			return PannelloConfig.Int( "LowerReagentCostCap", 100 ); // regolabile dal pannello
		}

		public static int LowerManaCostCap() {
			return PannelloConfig.Int( "LowerManaCostCap", 90 ); // regolabile dal pannello
		}

		public static int EnhancePotionCap(Mobile m) 
		{
			if (m is PlayerMobile && ((PlayerMobile)m).Alchemist())
				return 100;
			
			return 50;
		}

		public static int LuckCap() {
			return PannelloConfig.Int( "LuckCap", 4000 ); // regolabile dal pannello
		}

		public static double BandageSpeedMin() {
			return PannelloConfig.Double( "BandageSpeedMin", 3.0 ); // regolabile dal pannello
		}

		public static double MinimumSwingDelaySeconds() {
			return PannelloConfig.Double( "MinimumSwingDelaySeconds", 1.25 ); // regolabile dal pannello
		}

		public static int SwingSpeedCap() {
			return PannelloConfig.Int( "SwingSpeedCap", 100 ); // regolabile dal pannello
		}

		public static int HitChanceCap() {
			return PannelloConfig.Int( "HitChanceCap", 45 ); // regolabile dal pannello
		}

		public static int DefendChanceCap() {
			return PannelloConfig.Int( "DefendChanceCap", 45 ); // regolabile dal pannello
		}

		public static int CastSpeedCap() {
			return PannelloConfig.Int( "CastSpeedCap", 2 ); // regolabile dal pannello
		}

		public static int CastSpeedCap( Mobile from ) {
			if ( from != null && from.Skills[SkillName.Chivalry].Value >= 70.0 )
			{
				if ( from.Skills[SkillName.Magery].Value >= 70.0 || from.Skills[SkillName.Necromancy].Value >= 70.0 )
					return 2;

				return 4;
			}

			return CastSpeedCap();
		}

		public static int CastSpeedCap( Mobile from, SkillName castSkill ) {
			if ( castSkill == SkillName.Chivalry )
				return CastSpeedCap( from );

			return CastSpeedCap();
		}

		public static int PhylacterySkillStatGainCap() {
			return PannelloConfig.Int( "PhylacterySkillStatGainCap", 14 ); // regolabile dal pannello
		}

		public static int CastRecoveryCap() {
			return PannelloConfig.Int( "CastRecoveryCap", 6 ); // regolabile dal pannello
		}

		public static int DamageIncreaseCap() {
			return PannelloConfig.Int( "DamageIncreaseCap", 300 ); // regolabile dal pannello
		}

		public static int RealSpellDamageCap() {
			if (SpellDamage() > SpellDamageIncreaseVsMonsters() && SpellDamageIncreaseVsMonsters() > 0) {
				return SpellDamageIncreaseVsMonsters();
			} else {
				return SpellDamage();
			}
		}

		public static int WeaponSpeedCap() {
			return PannelloConfig.Int( "WeaponSpeedCap", 100 ); // regolabile dal pannello
		}
	
		public static int curseincrease() // base for balancelevel calculation - higher means quicker increases, lower for less
		{
			return PannelloConfig.Int( "curseincrease", 3000 ); // regolabile dal pannello
		}
		
		public static double DamageToPets()
		{
			return PannelloConfig.Double( "DamageToPets", 1.0 ); // regolabile dal pannello
		}
		
		public static int CriticalToPets()
		{
			return PannelloConfig.Int( "CriticalToPets", 0 ); // regolabile dal pannello
		}
		
		//gadget2013 edits
		// ******************************************************************************************************************************************
		// This section defines whether the simulated Player Vendor system is active or not, as well as defines
		// its properties. Simulated Player Vendor system allows to use player vendors in solo mode. The "virtual"
		// bot sales will be simulated at certain time periods. Recent sales can be viewed (up to 5 by default) by
		// talking and naming the vendor by name and saying the word "report", e.g. if the vendor's name is Calder,
		// saying "Calder report" will make the given vendor named Calder report on recent sales, if there were any.

		public static bool EnableSimulatedPVSales( Mobile vendor ) // If enabled, Player Vendors will try to randomly "sell" items to virtual bot adventurers every 10 minutes (by default), see additional settings in Mobiles/PlayerVendor.cs.
		{
			
			Region reg = Region.Find( vendor.Location, vendor.Map );

			if (reg.IsPartOf(typeof(SafeRegion) ) || reg.IsPartOf(typeof(PublicRegion)))
			    return true;
			
		    	return false;
		}

		public static bool EnableRandomPVAdvertisements( Mobile vendor ) // If enabled, Player Vendors will randomly shout advertisement lines based on sold item names and descriptions
		{
		    	Region reg = Region.Find( vendor.Location, vendor.Map );

			if (reg.IsPartOf(typeof(SafeRegion) ) || reg.IsPartOf(typeof(PublicRegion)))
			    return true;
			
		    	return false;
		}

		public static bool PVChargeForServicePerUODay( Mobile vendor ) // If enabled, Player Vendors will charge a certain amount of money (dependent on the total price of the items for sale) for their services every UO day
		{
		    	Region reg = Region.Find( vendor.Location, vendor.Map );

			if (reg.IsPartOf(typeof(SafeRegion) ) || reg.IsPartOf(typeof(PublicRegion)))
			    return true;
			
		    	return false;
		}

		public static bool AllowFreePVPlacement() // If enabled, Player Vendors can be placed anywhere on the map except in other player's houses and in private houses
		{
		    return PannelloConfig.Bool( "AllowFreePVPlacement", true ); // regolabile dal pannello
		}
		// ******************************************************************************************************************************************


		// ******************************************************************************************************************************************

		public static int GetDifficultyLevel( Point3D loc, Map map ) // THESE ARE DUNGEON DIFFICULTY LEVELS FROM -1 (EASY) TO 0 (NORMAL) UP TO 4 (DEADLY)
		{
			int Heat = -5;

			Region reg = Region.Find( loc, map );

			if ( map == Map.Felucca )
			{
				if ( reg.IsPartOf( "the Lodoria Sewers" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "the Lizardman Cave" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "the Ratmen Cave" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "the Crypt" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "Dungeon Wrong" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "the Volcanic Cave" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "Terathan Keep" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Dungeon Shame" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Ice Fiend Lair" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "the Frozen Hells" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "Dungeon Hythloth" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "the Mind Flayer City" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the City of Embers" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "Dungeon Destard" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Dungeon Despise" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Dungeon Deceit" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Dungeon Covetous" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Lodoria Catacombs" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "the Halls of Undermountain" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Vault of the Black Knight" ) ){ Heat = 4; } // -- IN SERPENT ISLAND
				else if ( reg.IsPartOf( "the Crypts of Dracula" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Castle of Dracula" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "Stonegate Castle" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Ancient Elven Mine" ) ){ Heat = 4; }

				else if ( reg.IsPartOf( "Morgaelin's Inferno" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Zealan Tombs" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Temple of Osirus" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "Argentrock Castle" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Daemon's Crag" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Hall of the Mountain King" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Depths of Carthax Lake" ) ){ Heat = 4; }

				else if ( reg.IsPartOf( "the Montor Sewers" ) ){ Heat = 0; }

				else if ( reg.IsPartOf( "Mangar's Tower" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "Mangar's Chamber" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Kylearan's Tower" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "Harkyn's Castle" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "the Catacombs" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "the Lower Catacombs" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "the Sewers" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Mines" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "the Cellar" ) ){ Heat = 0; }

				else if ( reg.IsPartOf( "the Sanctum of Saltmarsh" ) ){ Heat = 3; }
			}
			else if ( map == Map.Trammel )
			{
				if ( reg.IsPartOf( "the Ancient Pyramid" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Mausoleum" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "Dungeon Clues" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "Dardin's Pit" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "Frostwall Caverns" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "Dungeon Abandon" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "Dungeon Exodus" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Fires of Hell" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Frozen Dungeon" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Mines of Morinia" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Perinian Depths" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Ratmen Lair" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Dungeon of Time Awaits" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "Castle Exodus" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Cave of Banished Mages" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the City of the Dead" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "the Dragon's Maw" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Cave of the Zuluu" ) ){ Heat = 0; }
				else if ( reg.IsPartOf( "the Tower of Brass" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "the Caverns of Poseidon" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "the Lost Graveyard" ) ){ Heat = 1; }

				else if ( reg.IsPartOf( "the Accursed Maze" ) ){ Heat = -1; }
				else if ( reg.IsPartOf( "the Chamber of Bane" ) ){ Heat = -1; }
				else if ( reg.IsPartOf( "Coldhall Depths" ) ){ Heat = -1; }
				else if ( reg.IsPartOf( "the Dark Sanctum" ) ){ Heat = -1; }
				else if ( reg.IsPartOf( "the Forgotten Tombs" ) ){ Heat = -1; }
				else if ( reg.IsPartOf( "the Magma Vaults" ) ){ Heat = -1; }
				else if ( reg.IsPartOf( "the Shrouded Grave" ) ){ Heat = -1; }

				else if ( reg.IsPartOf( "the Ruins of the Black Blade" ) ){ Heat = 2; }

				else if ( reg.IsPartOf( "Steamfire Cave" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Kuldara Sewers" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Crypts of Kuldar" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Vordo's Castle" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Vordo's Dungeon" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Vordo's Castle Grounds" ) ){ Heat = 3; }

			}
			else if ( map == Map.Malas )
			{
				if ( reg.IsPartOf( "the Ancient Prison" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "the Cave of Fire" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Cave of Souls" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Dungeon Ankh" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Dungeon Bane" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Dungeon Hate" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Dungeon Scorn" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "Dungeon Torment" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "Dungeon Vile" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Dungeon Wicked" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "Dungeon Wrath" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Flooded Temple" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Gargoyle Crypts" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "the Serpent Sanctum" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Tomb of the Fallen Wizard" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Castle of the Black Knight" ) ){ Heat = 4; }
				
			}
			else if ( map == Map.Tokuno )
			{
				if ( reg.IsPartOf( "the Altar of the Blood God" ) ){ Heat = 2; }
			}
			else if ( map == Map.Ilshenar )
			{
				if ( loc.X < 1007 && loc.Y < 1279 )
				{
					// DarkMoor
					Heat = 1;
				}
				else if ( reg.IsPartOf( "Widow's Lament" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "Doom" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "Doom Gauntlet" ) ){ Heat = 4; }
				else 
				{
					if ( reg.IsPartOf( "the Glacial Scar" ) ){ Heat = 2; }
					else if ( Server.Misc.Worlds.GetRegionName( map, loc ) == "the Underworld" ){ Heat = 3; }
					else if ( reg.IsPartOf( typeof( DungeonRegion ) ) ){ Heat = 4; }
				}
			}
			else if ( map == Map.TerMur )
			{
				if ( reg.IsPartOf( "the Blood Temple" ) ){ Heat = 3; } // -- IN ISLES OF DREAD
				else if ( reg.IsPartOf( "the Tombs" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Corrupt Pass" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Crypt" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Great Pyramid" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Altar of the Dragon King" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Ice Queen Fortress" ) ){ Heat = 3; } // -- IN ISLES OF DREAD
				else if ( reg.IsPartOf( "the Dungeon of the Lich King" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Dungeon of the Mad Archmage" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Halls of Ogrimar" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Ratmen Mines" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "Dungeon Rock" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Sakkhra Tunnel" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "the Spider Cave" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "the Storm Giant Lair" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Cave of the Ancient Wyrm" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Isle of the Lich" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Castle of the Mad Archmage" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Mage Mansion" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Island of the Storm Giant" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Orc Fort" ) ){ Heat = 2; }
				else if ( reg.IsPartOf( "the Hedge Maze" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Pixie Cave" ) ){ Heat = 1; }
				else if ( reg.IsPartOf( "the Forgotten Halls" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Undersea Castle" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Tomb of Kazibal" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Catacombs of Azerok" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Azure Castle" ) ){ Heat = 3; }
				else if ( reg.IsPartOf( "the Scurvy Reef" ) ){ Heat = 3; }

				else if ( reg.IsPartOf( "the Ancient Crash Site" ) ){ Heat = 4; }
				else if ( reg.IsPartOf( "the Ancient Sky Ship" ) ){ Heat = 4; }
			}

			return Heat;
		}
	}
}
