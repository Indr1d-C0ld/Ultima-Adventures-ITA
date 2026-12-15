using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Server;

namespace Server.Misc
{
	/// <summary>
	/// Valori di MyServerSettings modificabili dal pannello di amministrazione senza ricompilare.
	/// File: Data/pannello-impostazioni.cfg, righe "Chiave=valore" (scritte dal pannello).
	/// Una chiave assente vale il predefinito scritto nel codice. Ricarica: comando del pannello o riavvio.
	/// Alcune impostazioni vengono lette solo all'avvio del server: hanno effetto al riavvio successivo.
	/// </summary>
	public static class PannelloConfig
	{
		private static Dictionary<string, string> m_Valori = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
		private static bool m_Caricato;
		private static readonly object m_Lock = new object();

		public static string FilePath { get { return Path.Combine( Core.BaseDirectory, Path.Combine( "Data", "pannello-impostazioni.cfg" ) ); } }

		/// <summary>
		/// Minimi e massimi: un valore fuori intervallo viene riportato al limite più vicino, qualunque cosa ci sia
		/// nel file. Alcuni valori sbagliati bloccavano o facevano cadere il server (StatBonusCap da 1 a 9: ciclo
		/// infinito; SpellDamage da 0 a 2 e HomeDecay 0: divisione per zero; PrigioneMappa fuori dalle mappe: crash
		/// all'avvio). Gli stessi limiti sono in Pannello/impostazioni-meta.json (controllati dal pannello).
		/// </summary>
		private static readonly Dictionary<string, double[]> m_Limiti = new Dictionary<string, double[]>( StringComparer.OrdinalIgnoreCase )
		{
			{ "PannelloApiPorta", new double[] { 1024, 65535 } },
			{ "BalanceGoldSwing", new double[] { 0, 45 } },
			{ "BalanceMonsterSwing", new double[] { 0, 0.9 } },
			{ "BandageSpeedMin", new double[] { 0.5, 30 } },
			{ "BardSongMinDurationCap", new double[] { 1, 120 } },
			{ "BeginnerProtectionHours", new double[] { 0, 1000 } },
			{ "BeginnerProtectionSkillPoints", new double[] { 0, 7000 } },
			{ "CastRecoveryCap", new double[] { 0, 10 } },
			{ "CastSpeedCap", new double[] { 0, 6 } },
			{ "CriticalToPets", new double[] { 0, 100 } },
			{ "curseincrease", new double[] { 1, 100000 } },
			{ "DamageIncreaseCap", new double[] { 0, 500 } },
			{ "DamageToPets", new double[] { 1, 5 } },
			{ "DefendChanceCap", new double[] { 0, 100 } },
			{ "FameCap", new double[] { 2000, 32000 } },
			{ "FloorTrapTrigger", new double[] { 0, 100 } },
			{ "GetTimeBetweenArtifactQuests", new double[] { 0, 43200 } },
			{ "GetTimeBetweenQuests", new double[] { 0, 10080 } },
			{ "GetUnidentifiedChance", new double[] { 0, 100 } },
			{ "HiddenChestDifficultyAmbrosia", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyAszuna", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyBottleWorldOfKuldar", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyDarkMoor", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyDefault", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyGaia", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyIslesOfDread", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyLodoria", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyMidlands", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyMoonOfLuna", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultySavagedEmpire", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultySerpentIsland", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultySosaria", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyUmberVeil", new double[] { 0.5, 3 } },
			{ "HiddenChestDifficultyUnderworld", new double[] { 0.5, 3 } },
			{ "HitChanceCap", new double[] { 0, 100 } },
			{ "HomeDecay", new double[] { 1, 3650 } },
			{ "InspirationGainMultiplier", new double[] { 1, 5 } },
			{ "KarmaMax", new double[] { 1000, 32000 } },
			{ "KarmaMin", new double[] { -32000, -1000 } },
			{ "LowerManaCostCap", new double[] { 10, 100 } },
			{ "LowerReagentCostCap", new double[] { 0, 100 } },
			{ "LuckCap", new double[] { 0, 10000 } },
			{ "MaxAccountsPerIP", new double[] { 1, 100 } },
			{ "MaxInspirationMinutes", new double[] { 0, 1440 } },
			{ "MinimumSwingDelaySeconds", new double[] { 0.5, 5 } },
			{ "newstatcap", new double[] { 100, 1000 } },
			{ "PhylacterySkillStatGainCap", new double[] { 0, 50 } },
			{ "PrigioneAreaAltezza", new double[] { 1, 500 } },
			{ "PrigioneAreaLarghezza", new double[] { 1, 500 } },
			{ "PrigioneAreaX", new double[] { 0, 7167 } },
			{ "PrigioneAreaY", new double[] { 0, 4095 } },
			{ "PrigioneMappa", new double[] { 0, 36 } },
			{ "PrigioneX", new double[] { 0, 7167 } },
			{ "PrigioneY", new double[] { 0, 4095 } },
			{ "ReflectDamageCap", new double[] { 0, 300 } },
			{ "RegenHitsCap", new double[] { 0, 18 } },
			{ "RegenManaCap", new double[] { 0, 18 } },
			{ "RegenStamCap", new double[] { 0, 24 } },
			{ "RestMinutesPerInspirationMinute", new double[] { 0.5, 60 } },
			{ "ServerSaveMinutes", new double[] { 5, 1440 } },
			{ "skillcap", new double[] { 7000, 100000 } },
			{ "skillcapalien", new double[] { 10000, 100000 } },
			{ "skillcapbarbaric", new double[] { 10000, 100000 } },
			{ "skillcapwanted", new double[] { 10000, 100000 } },
			{ "SoulForceCap", new double[] { 12000, 1000000 } },
			{ "SoulForceMin", new double[] { 0, 10000 } },
			{ "SpawnedChestDifficultyAmbrosia", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyAszuna", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyBottleWorldOfKuldar", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyDarkMoor", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyDefault", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyGaia", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyIslesOfDread", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyLodoria", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyMidlands", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyMoonOfLuna", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultySavagedEmpire", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultySerpentIsland", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultySosaria", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyUmberVeil", new double[] { 0.5, 3 } },
			{ "SpawnedChestDifficultyUnderworld", new double[] { 0.5, 3 } },
			{ "SpellDamage", new double[] { 3, 1000 } },
			{ "SpellDamageIncreaseVsMonsters", new double[] { 3, 1000 } },
			{ "SpellDamageIncreaseVsPlayers", new double[] { 0, 300 } },
			{ "StatBonusCap", new double[] { 10, 1000 } },
			{ "StatGainDelayMinutes", new double[] { 0, 1440 } },
			{ "SwingSpeedCap", new double[] { 0, 100 } },
			{ "TrainerMaxSkill", new double[] { 20, 100 } },
			{ "VarietyGainMultiplier", new double[] { 1, 5 } },
			{ "VarietySkillsNeeded", new double[] { 2, 10 } },
			{ "VarietyWindowMinutes", new double[] { 0, 10080 } },
			{ "WeaponSpeedCap", new double[] { 0, 100 } },
			{ "WyrmBody", new double[] { 1, 4095 } },
		};

		private static double Limita( string chiave, double v, double predefinito )
		{
			if ( double.IsNaN( v ) || double.IsInfinity( v ) ) return predefinito;
			double[] l;
			if ( m_Limiti.TryGetValue( chiave, out l ) )
			{
				if ( v < l[0] ) v = l[0];
				if ( v > l[1] ) v = l[1];
			}
			return v;
		}

		public static void Ricarica()
		{
			Dictionary<string, string> d = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
			try
			{
				if ( File.Exists( FilePath ) )
					foreach ( string riga in File.ReadAllLines( FilePath ) )
					{
						string l = riga.Trim();
						if ( l.Length == 0 || l[0] == '#' ) continue;
						int i = l.IndexOf( '=' );
						if ( i <= 0 ) continue;
						d[l.Substring( 0, i ).Trim()] = l.Substring( i + 1 ).Trim();
					}
			}
			catch ( Exception e ) { Console.WriteLine( "PannelloConfig: errore di lettura: {0}", e.Message ); }

			lock ( m_Lock ) { m_Valori = d; m_Caricato = true; }
		}

		private static bool Trova( string chiave, out string v )
		{
			if ( !m_Caricato ) Ricarica();
			lock ( m_Lock ) return m_Valori.TryGetValue( chiave, out v );
		}

		public static Dictionary<string, string> Valori()
		{
			if ( !m_Caricato ) Ricarica();
			lock ( m_Lock ) return new Dictionary<string, string>( m_Valori, StringComparer.OrdinalIgnoreCase );
		}

		public static int Int( string chiave, int predefinito )
		{
			string v; int r;
			if ( !Trova( chiave, out v ) || !int.TryParse( v, NumberStyles.Integer, CultureInfo.InvariantCulture, out r ) ) return predefinito;
			return (int)Limita( chiave, r, predefinito );
		}

		public static double Double( string chiave, double predefinito )
		{
			string v; double r;
			if ( !Trova( chiave, out v ) || !double.TryParse( v.Replace( ',', '.' ), NumberStyles.Float, CultureInfo.InvariantCulture, out r ) ) return predefinito;
			return Limita( chiave, r, predefinito );

		}

		public static bool Bool( string chiave, bool predefinito )
		{
			string v;
			if ( !Trova( chiave, out v ) ) return predefinito;
			v = v.ToLowerInvariant();
			if ( v == "true" || v == "1" || v == "si" || v == "sì" ) return true;
			if ( v == "false" || v == "0" || v == "no" ) return false;
			return predefinito;
		}

		public static string Str( string chiave, string predefinito )
		{
			string v;
			return Trova( chiave, out v ) ? v : predefinito;
		}
	}
}
