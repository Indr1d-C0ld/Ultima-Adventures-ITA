using System;
using System.Collections.Generic;
using Server;
using Server.Accounting;
using Server.Commands;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Misc
{
	/// <summary>
	/// Serate a tema, avviate dal pannello di amministrazione: per alcune ore chi è in gioco, o entra durante la
	/// serata, riceve una volta per account ispirazione (impara più in fretta) e, se previsto, un assegno d'oro in
	/// banca. Un annuncio a tutti apre la serata; [serata dice ai giocatori che cosa è in corso.
	/// Tenuta in memoria: un riavvio del server la chiude.
	/// </summary>
	public static class PannelloSerate
	{
		public class Serata
		{
			public DateTime Inizio, Fine;
			public double Minuti;
			public int Oro;
			public string Testo = "", Autore = "";
			public HashSet<string> Account = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
		}

		private static Serata m_Corrente;
		public static Serata Corrente { get { return m_Corrente != null && m_Corrente.Fine > DateTime.UtcNow ? m_Corrente : null; } }

		public static void Initialize()
		{
			EventSink.Login += new LoginEventHandler( delegate( LoginEventArgs e )
			{
				if ( Corrente != null )
					Timer.DelayCall( TimeSpan.FromSeconds( 15 ), new TimerStateCallback( DaiDopo ), e.Mobile );
			} );
			CommandSystem.Register( "serata", AccessLevel.Player, new CommandEventHandler( Serata_OnCommand ) );
		}

		public static Serata Avvia( double ore, double minuti, int oro, string testo, string autore )
		{
			if ( ore <= 0 || ore > 12 ) throw new ArgumentException( "durata non valida (da 1 a 12 ore)" );
			if ( minuti < 0 || minuti > 240 ) throw new ArgumentException( "ispirazione non valida (da 0 a 240 minuti)" );
			if ( oro < 0 || oro > 10000 ) throw new ArgumentException( "oro non valido (da 0 a 10.000)" );
			if ( minuti == 0 && oro == 0 ) throw new ArgumentException( "una serata deve dare ispirazione, oro o entrambi" );

			Serata s = new Serata();
			s.Inizio = DateTime.UtcNow;
			s.Fine = s.Inizio + TimeSpan.FromHours( ore );
			s.Minuti = minuti; s.Oro = oro; s.Testo = testo ?? ""; s.Autore = autore ?? "";
			m_Corrente = s;

			if ( s.Testo.Length > 0 )
				World.Broadcast( 0x59, false, "[Serata] " + s.Testo );
			World.Broadcast( 0x59, false, String.Format( "[Serata] Per le prossime {0} ore, a chi è in gioco: {1}. Digita [serata per i dettagli.", (int)Math.Round( ore ), Premio( s ) ) );

			foreach ( NetState ns in NetState.Instances )
				if ( ns.Mobile != null )
					Dai( ns.Mobile );
			return s;
		}

		public static bool Termina()
		{
			if ( Corrente == null ) return false;
			m_Corrente = null;
			World.Broadcast( 0x59, false, "[Serata] La serata è finita. Grazie a chi c'era!" );
			return true;
		}

		private static string Premio( Serata s )
		{
			List<string> p = new List<string>();
			if ( s.Minuti > 0 ) p.Add( String.Format( "{0} minuti di ispirazione", (int)s.Minuti ) );
			if ( s.Oro > 0 ) p.Add( String.Format( "un assegno di {0} monete d'oro in banca", s.Oro ) );
			return String.Join( " e ", p.ToArray() );
		}

		private static void DaiDopo( object o ) { Dai( o as Mobile ); }

		private static void Dai( Mobile m )
		{
			Serata s = Corrente;
			PlayerMobile pm = m as PlayerMobile;
			if ( s == null || pm == null || pm.Deleted || pm.NetState == null || pm.AccessLevel != AccessLevel.Player || pm.Account == null )
				return;
			if ( !s.Account.Add( pm.Account.Username ) )
				return;   // una volta per account

			if ( s.Minuti > 0 )
				pm.InspirationMinutes = Math.Min( pm.InspirationMinutes + s.Minuti, Math.Max( MyServerSettings.MaxInspirationMinutes(), s.Minuti ) );
			if ( s.Oro > 0 && pm.BankBox != null )
				pm.BankBox.DropItem( new BankCheck( s.Oro ) );
			pm.SendMessage( 0x59, "È in corso una serata a tema: ricevi {0}.{1}", Premio( s ), s.Testo.Length > 0 ? " " + s.Testo : "" );
			pm.FixedParticles( 0x376A, 9, 32, 5005, EffectLayer.Waist );
			pm.PlaySound( 0x1F7 );
		}

		[Usage( "serata" )]
		[Description( "Mostra la serata a tema in corso." )]
		public static void Serata_OnCommand( CommandEventArgs e )
		{
			Serata s = Corrente;
			if ( s == null )
			{
				e.Mobile.SendMessage( "Nessuna serata a tema in corso. Lo staff le annuncia in gioco e nel canale Telegram." );
				return;
			}
			TimeSpan resta = s.Fine - DateTime.UtcNow;
			e.Mobile.SendMessage( 0x59, "Serata a tema in corso, ancora per {0} ore e {1} minuti: a chi entra in gioco {2} (una volta per account).", (int)resta.TotalHours, resta.Minutes, Premio( s ) );
			if ( s.Testo.Length > 0 ) e.Mobile.SendMessage( 0x59, s.Testo );
		}
	}
}
