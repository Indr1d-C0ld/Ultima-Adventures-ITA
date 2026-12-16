using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Server;
using Server.Mobiles;

namespace Server.Misc
{
	/// <summary>
	/// Addestramento a voce in italiano. Il client riconosce da sé solo alcune parole chiave: qui il server
	/// capisce anche dal testo «addestra», «insegnami», ... e i nomi italiani delle abilità (quelli del client
	/// e della guida), così «addestra magia» funziona come «train magery».
	/// </summary>
	public static class AddestramentoItaliano
	{
		private static readonly Regex m_Parola = new Regex( @"\b(addestr\w*|insegn\w*|allenami|allenarmi)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant );

		// nome italiano (minuscolo, senza accenti) -> abilità; i più lunghi prima, così "conoscenza animali" vince su "animali"
		private static readonly List<KeyValuePair<string, SkillName>> m_Nomi = new List<KeyValuePair<string, SkillName>>();

		static AddestramentoItaliano()
		{
			Aggiungi( SkillName.Alchemy, "alchimia" );
			Aggiungi( SkillName.Anatomy, "anatomia" );
			Aggiungi( SkillName.AnimalLore, "conoscenza animali", "conoscenza degli animali", "druidismo" );
			Aggiungi( SkillName.ItemID, "identificare oggetti", "identificazione oggetti", "commercio" );
			Aggiungi( SkillName.ArmsLore, "conoscenza armi", "conoscenza delle armi" );
			Aggiungi( SkillName.Parry, "parata", "parare" );
			Aggiungi( SkillName.Begging, "accattonaggio", "elemosina" );
			Aggiungi( SkillName.Blacksmith, "fabbro", "forgiare" );
			Aggiungi( SkillName.Fletching, "costruzione archi", "costruzione archi e frecce", "arcieria" );
			Aggiungi( SkillName.Peacemaking, "pacificazione", "pacificare" );
			Aggiungi( SkillName.Camping, "accampamento", "campeggio" );
			Aggiungi( SkillName.Carpentry, "carpenteria", "falegnameria" );
			Aggiungi( SkillName.Cartography, "cartografia" );
			Aggiungi( SkillName.Cooking, "cucina", "cucinare" );
			Aggiungi( SkillName.DetectHidden, "rivelare nascosti", "scoprire nascosti" );
			Aggiungi( SkillName.Discordance, "discordia" );
			Aggiungi( SkillName.EvalInt, "valutare intelligenza" );
			Aggiungi( SkillName.Healing, "guarigione", "curare" );
			Aggiungi( SkillName.Fishing, "pesca", "pescare" );
			Aggiungi( SkillName.Forensics, "medicina legale" );
			Aggiungi( SkillName.Herding, "pastorizia" );
			Aggiungi( SkillName.Hiding, "nascondersi" );
			Aggiungi( SkillName.Provocation, "provocazione" );
			Aggiungi( SkillName.Inscribe, "scrittura arcana", "iscrizione" );
			Aggiungi( SkillName.Lockpicking, "scassinare", "scasso" );
			Aggiungi( SkillName.Magery, "magia" );
			Aggiungi( SkillName.MagicResist, "resistenza magica", "resistere agli incantesimi" );
			Aggiungi( SkillName.Tactics, "tattica" );
			Aggiungi( SkillName.Snooping, "curiosare", "frugare" );
			Aggiungi( SkillName.Musicianship, "musica" );
			Aggiungi( SkillName.Poisoning, "avvelenamento", "avvelenare" );
			Aggiungi( SkillName.Archery, "tiro con l'arco", "tiro con larco", "tiro con arco", "mira" );
			Aggiungi( SkillName.SpiritSpeak, "parlare con gli spiriti" );
			Aggiungi( SkillName.Stealing, "furto", "rubare" );
			Aggiungi( SkillName.Tailoring, "sartoria" );
			Aggiungi( SkillName.AnimalTaming, "addomesticare animali", "addestrare animali", "addomesticare" );
			Aggiungi( SkillName.TasteID, "assaggiare", "assaggio" );
			Aggiungi( SkillName.Tinkering, "meccanica" );
			Aggiungi( SkillName.Tracking, "seguire tracce", "seguire le tracce" );
			Aggiungi( SkillName.Veterinary, "veterinaria" );
			Aggiungi( SkillName.Swords, "scherma con spada", "spada", "scherma" );
			Aggiungi( SkillName.Macing, "combattere con mazza", "mazza" );
			Aggiungi( SkillName.Fencing, "lame leggere" );
			Aggiungi( SkillName.Wrestling, "lotta" );
			Aggiungi( SkillName.Lumberjacking, "taglialegna" );
			Aggiungi( SkillName.Mining, "estrazione mineraria", "minatore" );
			Aggiungi( SkillName.Meditation, "meditazione" );
			Aggiungi( SkillName.Stealth, "furtivita" );
			Aggiungi( SkillName.RemoveTrap, "disinnescare trappole" );
			Aggiungi( SkillName.Necromancy, "negromanzia" );
			Aggiungi( SkillName.Focus, "concentrazione" );
			Aggiungi( SkillName.Chivalry, "cavalleria" );
			Aggiungi( SkillName.Bushido, "bushido" );
			Aggiungi( SkillName.Ninjitsu, "ninjitsu", "ninjutsu" );
			m_Nomi.Sort( delegate( KeyValuePair<string, SkillName> a, KeyValuePair<string, SkillName> b ) { return b.Key.Length.CompareTo( a.Key.Length ); } );
		}

		private static readonly Dictionary<SkillName, string> m_Nome = new Dictionary<SkillName, string>();

		/// <summary>Il nome italiano dell'abilità come nel client e nel manuale (es. «Addomesticare Animali»).</summary>
		public static string NomeItaliano( SkillName s )
		{
			string n;
			return m_Nome.TryGetValue( s, out n ) ? n : s.ToString();
		}

		private static void Aggiungi( SkillName s, params string[] nomi )
		{
			if ( !m_Nome.ContainsKey( s ) && nomi.Length > 0 )
			{
				string n = nomi[0];
				string[] parole = n.Split( ' ' );
				for ( int i = 0; i < parole.Length; i++ )
					if ( parole[i].Length > 0 && ( i == 0 || ( parole[i] != "con" && parole[i] != "gli" && parole[i] != "le" && parole[i] != "e" ) ) )
						parole[i] = char.ToUpper( parole[i][0] ) + parole[i].Substring( 1 );
				m_Nome[s] = String.Join( " ", parole ).Replace( "Tiro con L'arco", "Tiro con l'Arco" ).Replace( "Furtivita", "Furtività" );
			}

			foreach ( string n in nomi )
				m_Nomi.Add( new KeyValuePair<string, SkillName>( n, s ) );
		}

		/// <summary>Minuscolo, senza accenti, spazi semplici, apostrofi tipografici normalizzati.</summary>
		public static string Normalizza( string s )
		{
			if ( s == null ) return "";
			string d = s.ToLowerInvariant().Replace( '’', '\'' ).Normalize( NormalizationForm.FormD );
			StringBuilder b = new StringBuilder( d.Length + 2 );
			b.Append( ' ' );
			foreach ( char c in d )
			{
				if ( CharUnicodeInfo.GetUnicodeCategory( c ) == UnicodeCategory.NonSpacingMark ) continue;
				b.Append( char.IsLetterOrDigit( c ) || c == '\'' ? c : ' ' );
			}
			b.Append( ' ' );
			return Regex.Replace( b.ToString(), " +", " " );
		}

		/// <summary>La frase chiede un addestramento («addestra», «insegnami», ...).</summary>
		public static bool ChiedeAddestramento( string speech )
		{
			return speech != null && m_Parola.IsMatch( speech );
		}

		/// <summary>L'abilità nominata nella frase, se c'è (parola intera).</summary>
		public static bool TrovaAbilita( string speech, out SkillName skill )
		{
			string t = Normalizza( speech );
			foreach ( KeyValuePair<string, SkillName> kv in m_Nomi )
			{
				if ( t.Contains( " " + kv.Key + " " ) )
				{
					skill = kv.Value;
					return true;
				}
			}
			skill = SkillName.Alchemy;
			return false;
		}

		/// <summary>Se nessun maestro è stato chiamato per nome, risponde solo il maestro più vicino entro 4 passi
		/// (altrimenti risponderebbero tutti quelli nei paraggi).</summary>
		public static bool MaestroPiuVicino( BaseCreature io, Mobile da )
		{
			if ( io == null || da == null || !io.CanTeach || io.Controlled || !io.Alive || !io.InRange( da, 4 ) )
				return false;
			BaseCreature migliore = null;
			double dist = double.MaxValue;
			foreach ( Mobile m in da.GetMobilesInRange( 4 ) )
			{
				BaseCreature bc = m as BaseCreature;
				if ( bc == null || !bc.CanTeach || bc.Controlled || !bc.Alive || bc.Deleted ) continue;
				double d = da.GetDistanceToSqrt( bc );
				if ( d < dist || ( d == dist && migliore != null && bc.Serial.Value < migliore.Serial.Value ) )
				{
					migliore = bc;
					dist = d;
				}
			}
			return migliore == io;
		}
	}
}
