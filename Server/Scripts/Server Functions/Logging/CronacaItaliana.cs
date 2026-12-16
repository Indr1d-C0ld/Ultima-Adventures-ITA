using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Server;
using Server.Mobiles;

namespace Server.Misc
{
	/// <summary>
	/// La cronaca dei banditori in italiano. Le frasi originali erano composte in inglese ("X the Grandmaster
	/// Archer had slain a balron") e il dizionario del gioco non le copriva: qui si compongono direttamente in
	/// italiano, con il titolo del personaggio ("Gambero, gran maestro arciere,"), l'accordo al femminile e i
	/// nomi di creature e oggetti tradotti dal dizionario (Localization.Translate).
	/// Ogni riga ha la forma "Soggetto verbo ...", con il verbo che comincia da "ha", "è" o "si è": le
	/// chiacchiere di taverna ci inseriscono "che" ("ho sentito voci su Gambero, che ha sconfitto...").
	/// </summary>
	public static class CronacaItaliana
	{
		private static readonly Dictionary<string, string> m_Livelli = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase )
		{
			{ "Aspiring", "aspirante {0}" }, { "Neophyte", "{0} alle prime armi" }, { "Novice", "{0} novizio" },
			{ "Apprentice", "apprendista {0}" }, { "Journeyman", "{0} provetto" }, { "Expert", "{0} esperto" },
			{ "Adept", "{0} adepto" }, { "Master", "maestro {0}" }, { "Grandmaster", "gran maestro {0}" },
			{ "Elder", "{0} anziano" }, { "Legendary", "{0} leggendario" }, { "Tatsujin", "{0} tatsujin" },
			{ "Kengo", "{0} kengo" }, { "Shinobi", "{0} shinobi" }, { "Ka-ge", "{0} ka-ge" },
		};

		public static string T( string en )
		{
			if ( String.IsNullOrEmpty( en ) ) return en;
			try { return Localization.Translate( en ) ?? en; } catch { return en; }
		}

		/// <summary>"o" o "a" per i participi ("è entrato", "è entrata").</summary>
		public static string O( Mobile m ) { return m != null && m.Female ? "a" : "o"; }

		/// <summary>Il titolo del personaggio in italiano, in minuscolo ("gran maestro arciere").</summary>
		public static string Titolo( Mobile m )
		{
			if ( m == null ) return "";
			if ( !String.IsNullOrEmpty( m.Title ) )
				return T( m.Title.Trim() );
			string t = GetPlayerInfo.GetSkillTitle( m ) ?? "";
			if ( t == "Titan of Ether" ) return "titano dell'Etere";
			if ( t == "Village Idiot" ) return "scemo del villaggio";
			int sp = t.IndexOf( ' ' );
			if ( sp > 0 )
			{
				string livello = t.Substring( 0, sp ), mestiere = t.Substring( sp + 1 );
				string modello;
				if ( m_Livelli.TryGetValue( livello, out modello ) )
					return String.Format( modello, T( mestiere ).ToLowerInvariant() );
			}
			return T( t ).ToLowerInvariant();
		}

		/// <summary>"Gambero, gran maestro arciere," (con la virgola finale, se c'è un titolo).</summary>
		public static string Soggetto( Mobile m )
		{
			if ( m == null ) return "Qualcuno";
			string t = Titolo( m );
			return t.Length > 0 ? m.Name + ", " + t + "," : m.Name;
		}

		/// <summary>Nome di una creatura o di un oggetto, dal dizionario del gioco.</summary>
		public static string Cosa( string en )
		{
			string s = ( en ?? "" ).Trim();
			string t = T( s );
			if ( t != s )
			{
				// "the Key of Chaos" → "Chiave di Caos": il dizionario a volte perde l'articolo
				Match art = Regex.Match( s, "^(a|an|the) ", RegexOptions.IgnoreCase );
				if ( art.Success && !Regex.IsMatch( t, @"^(il|lo|la|i|gli|le|un|uno|una) |^(l'|un')", RegexOptions.IgnoreCase ) )
					t = Articolo( t, art.Groups[1].Value.ToLowerInvariant() == "the" ) + t;
				return Pulisci( t );
			}

			// senza traduzione con l'articolo inglese: si ritenta sul solo nome e si mette l'articolo italiano
			Match a = Regex.Match( s, "^(a|an|the) (.+)$", RegexOptions.IgnoreCase );
			if ( a.Success )
			{
				string nome = T( a.Groups[2].Value );
				if ( nome != a.Groups[2].Value )
					return Pulisci( Articolo( nome, a.Groups[1].Value.ToLowerInvariant() == "the" ) + nome );
			}
			return s;
		}

		private static readonly string[] m_Femminili = new string[] { "chiave", "lente", "croce", "pelle", "nave", "torre", "fonte", "luce", "mente", "morte", "notte" };

		/// <summary>Articolo italiano indovinato dalla prima parola: "la Chiave", "il Cubo", "l'Elmo", "un Uovo".</summary>
		private static string Articolo( string nome, bool determinativo )
		{
			string w = nome.Split( ' ' )[0].ToLowerInvariant();
			if ( w.Length == 0 ) return "";
			bool femm = w.EndsWith( "a" ) || Array.IndexOf( m_Femminili, w ) >= 0;
			bool vocale = "aeiouàèéìòù".IndexOf( w[0] ) >= 0;
			bool plurale = w.EndsWith( "i" ) && w.Length > 3;
			if ( determinativo )
			{
				if ( plurale ) return vocale ? "gli " : "i ";
				if ( vocale ) return "l'";
				return femm ? "la " : ( w.StartsWith( "s" ) && w.Length > 1 && "aeiou".IndexOf( w[1] ) < 0 || w.StartsWith( "z" ) || w.StartsWith( "gn" ) ? "lo " : "il " );
			}
			if ( femm ) return vocale ? "un'" : "una ";
			return ( w.StartsWith( "s" ) && w.Length > 1 && "aeiou".IndexOf( w[1] ) < 0 || w.StartsWith( "z" ) ) ? "uno " : "un ";
		}

		/// <summary>Doppi articoli del dizionario ("il Il lich Re" → "il lich Re").</summary>
		private static string Pulisci( string s )
		{
			return Regex.Replace( s, @"\b(il|lo|la|i|gli|le|un|una|uno) (\1)\b ", "$1 ", RegexOptions.IgnoreCase );
		}


		// testi liberi passati dalle missioni (LogGenericQuest, LogStandard, LogGeneric): frasi intere note...
		private static readonly Dictionary<string, string> m_Frasi = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase )
		{
			{ "had a robot built", "si è fatt{o} costruire un robot" },
			{ "found a chest full of treasure in some strange pool", "ha trovato un forziere pieno di tesori in una strana fonte" },
			{ "had all of their coins turn to lead after drinking from a strange pool", "ha visto le sue monete trasformarsi in piombo dopo aver bevuto da una strana fonte" },
			{ "had all of their meager coins turn to gold after drinking from a strange pool", "ha visto le sue poche monete trasformarsi in oro dopo aver bevuto da una strana fonte" },
			{ "had an item vanish after drinking from a strange pool", "ha visto svanire un oggetto dopo aver bevuto da una strana fonte" },
			{ "has maintained the balance between order and chaos", "ha mantenuto l'equilibrio tra Ordine e Caos" },
			{ "has been brought back from the grave", "è tornat{o} dalla tomba" },
			{ "has been restored to life", "è stat{o} riportat{o} in vita" },
			{ "has been resurrected to this world", "è risort{o} in questo mondo" },
			{ "has become a death knight", "è diventat{o} un Cavaliere della Morte" },
			{ "has become a priest", "è diventat{o} un sacerdote" },
			{ "has become a Titan of Ether", "è diventat{o} un Titano dell'Etere" },
			{ "has freed a daemon", "ha liberato un demone" },
			{ "has hatched an alien", "ha fatto schiudere un alieno" },
			{ "has cleansed the Runes to the Chamber of Virtue", "ha purificato le Rune della Camera della Virtù" },
			{ "has corrupted the Runes of Virtue", "ha corrotto le Rune della Virtù" },
		};

		// ...e frasi che cominciano con un verbo noto, seguito dal nome di una cosa
		private static readonly string[,] m_Verbi = new string[,]
		{
			{ "has obtained ", "ha ottenuto " }, { "has found ", "ha trovato " }, { "has discovered ", "ha scoperto " },
			{ "has recovered ", "ha recuperato " }, { "has unearthed ", "ha dissotterrato " }, { "has acquired ", "ha acquisito " },
			{ "has assembled ", "ha assemblato " }, { "has created ", "ha creato " }, { "has destroyed ", "ha distrutto " },
			{ "has defeated ", "ha sconfitto " }, { "has slain ", "ha ucciso " }, { "has vanquished ", "ha annientato " },
			{ "has hatched ", "ha fatto schiudere " }, { "has become ", "è diventat{o} " }, { "has freed ", "ha liberato " },
			{ "defeated ", "ha sconfitto " }, { "has entered ", "è entrat{o} in " }, { "has completed ", "ha completato " },
		};

		/// <summary>Un'impresa raccontata con un testo inglese libero: frase nota, verbo noto + cosa, o dizionario.</summary>
		public static string Frase( Mobile m, string en )
		{
			string s = ( en ?? "" ).Trim().TrimEnd( '.', '!' ).Trim();
			string it;
			if ( m_Frasi.TryGetValue( s, out it ) )
				return it.Replace( "{o}", O( m ) );
			string intera = T( s );                 // frase intera già nel dizionario del gioco
			if ( intera != s )
				return Pulisci( intera );

			for ( int i = 0; i < m_Verbi.GetLength( 0 ); i++ )
			{
				if ( s.StartsWith( m_Verbi[i, 0], StringComparison.OrdinalIgnoreCase ) )
				{
					string cosa = s.Substring( m_Verbi[i, 0].Length );
					Match prigione = Regex.Match( cosa, "^(.+) locked in a Magical Prison$" );
					if ( prigione.Success )
						return m_Verbi[i, 1].Replace( "{o}", O( m ) ) + Cosa( prigione.Groups[1].Value ) + " in una prigione magica";
					return m_Verbi[i, 1].Replace( "{o}", O( m ) ) + Cosa( cosa );
				}
			}
			string tradotta = T( s );
			return tradotta;
		}

		/// <summary>La riga per la cronaca: "Soggetto verbo..." + data.</summary>
		public static string Riga( Mobile m, string verbo, string data )
		{
			return Soggetto( m ) + " " + verbo + "#" + data;
		}

		/// <summary>Per le chiacchiere di taverna: "Gambero, ..., ha sconfitto" → "Gambero, ..., che ha sconfitto".</summary>
		public static string ConChe( string riga )
		{
			if ( String.IsNullOrEmpty( riga ) ) return riga;
			Match m = Regex.Match( riga, "^(.*?)( (?:ha|è|si è|non ha) )" );
			if ( !m.Success ) return riga;
			return m.Groups[1].Value + " che" + m.Groups[2].Value + riga.Substring( m.Length );
		}
	}
}
