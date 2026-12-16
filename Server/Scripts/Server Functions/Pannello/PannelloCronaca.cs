using System;
using System.Collections.Generic;
using Server;
using Server.Mobiles;

namespace Server.Misc
{
	/// <summary>
	/// Cronaca delle imprese per il pannello e il canale Telegram: boss sconfitti, manufatti leggendari, imprese
	/// delle missioni. Testi composti in italiano (la cronaca dei banditori resta quella originale). Ultimi 200
	/// eventi in memoria, con un numero progressivo; il pannello li legge con "cronaca?dopo=N".
	/// </summary>
	public static class PannelloCronaca
	{
		public class Evento { public int Id; public DateTime Quando; public string Categoria, Testo; }

		private static readonly List<Evento> m_Eventi = new List<Evento>();
		private static int m_Ultimo;
		private const int Massimo = 200;

		public static IEnumerable<Evento> Dopo( int id )
		{
			List<Evento> l = new List<Evento>();
			foreach ( Evento e in m_Eventi ) if ( e.Id > id ) l.Add( e );
			return l;
		}

		public static int Ultimo { get { return m_Ultimo; } }

		public static void Aggiungi( string categoria, string testo )
		{
			if ( String.IsNullOrEmpty( testo ) ) return;
			Evento e = new Evento();
			e.Id = ++m_Ultimo; e.Quando = DateTime.UtcNow; e.Categoria = categoria; e.Testo = testo;
			m_Eventi.Add( e );
			if ( m_Eventi.Count > Massimo ) m_Eventi.RemoveAt( 0 );
		}

		private static bool Pubblico( Mobile m )
		{
			return m is PlayerMobile && m.AccessLevel == AccessLevel.Player;
		}

		private static string It( string s )
		{
			try { return Localization.Translate( s ) ?? s; } catch { return s; }
		}

		/// <summary>Un boss (fama oltre 16.000) sconfitto da un giocatore.</summary>
		public static void Boss( Mobile chi, string nomeNemico )
		{
			if ( !Pubblico( chi ) ) return;
			Aggiungi( "boss", String.Format( "⚔️ {0} ha sconfitto {1}.", chi.Name, CronacaItaliana.Cosa( nomeNemico ) ) );
		}

		public static void Manufatto( Mobile chi, string nome )
		{
			if ( !Pubblico( chi ) ) return;
			Aggiungi( "manufatto", String.Format( "✨ Gli dèi hanno creato un manufatto leggendario per {0}: {1}.", chi.Name, It( nome ) ) );
		}

		/// <summary>Un'impresa delle missioni, testo originale inglese ("has completed..."): solo se si traduce.</summary>
		public static void Impresa( Mobile chi, string testoInglese )
		{
			if ( !Pubblico( chi ) || String.IsNullOrEmpty( testoInglese ) ) return;
			string it = CronacaItaliana.Frase( chi, testoInglese );
			if ( it == testoInglese.Trim().TrimEnd( '.', '!' ).Trim() ) return;   // senza traduzione non si pubblica un testo misto
			Aggiungi( "impresa", String.Format( "🏆 {0} {1}.", chi.Name, it.TrimEnd( '.' ) ) );

		}
	}
}
