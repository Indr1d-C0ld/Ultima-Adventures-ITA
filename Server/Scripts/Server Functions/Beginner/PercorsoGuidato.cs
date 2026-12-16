using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Misc
{
	/// <summary>
	/// Percorso guidato dopo l'introduzione: tre tappe che insegnano le cose essenziali della prima ora, ognuna
	/// con una piccola ricompensa, e un premio quando sono fatte tutte.
	///   1. aprire la propria cassetta in banca;
	///   2. chiedere a un maestro che cosa insegna («addestra»);
	///   3. passare da un guaritore (chi resuscita e insegna Guarigione).
	/// Parte da solo quando un personaggio nuovo arriva per la prima volta in Sosaria. [percorso mostra le tappe e
	/// la direzione del banchiere, del maestro e del guaritore più vicini.
	/// Stato in PlayerMobile.PercorsoGuidato (bit): i personaggi di prima del percorso hanno il bit Escluso.
	/// </summary>
	public static class PercorsoGuidato
	{
		public const int Banca = 0x01, Maestro = 0x02, Guaritore = 0x04, Premiato = 0x08, Avviato = 0x10, Escluso = 0x100;
		private const int Tutte = Banca | Maestro | Guaritore;
		private const int OroTappa = 50, OroFinale = 300;
		private const double IspirazioneFinale = 30.0;   // minuti

		public static void Initialize()
		{
			CommandSystem.Register( "percorso", AccessLevel.Player, new CommandEventHandler( Percorso_OnCommand ) );
			CommandSystem.Register( "tappe", AccessLevel.Player, new CommandEventHandler( Percorso_OnCommand ) );
			Timer.DelayCall( TimeSpan.FromSeconds( 10 ), TimeSpan.FromSeconds( 10 ), new TimerCallback( Controlla ) );
		}

		private static bool InCorso( PlayerMobile pm )
		{
			return pm != null && pm.AccessLevel == AccessLevel.Player && ( pm.PercorsoGuidato & Escluso ) == 0
				&& ( pm.PercorsoGuidato & Premiato ) == 0;
		}

		/// <summary>Ogni 10 secondi: avvio per chi arriva in Sosaria, tappa della banca, tappa del guaritore.</summary>
		private static void Controlla()
		{
			foreach ( NetState ns in NetState.Instances )
			{
				PlayerMobile pm = ns.Mobile as PlayerMobile;
				if ( !InCorso( pm ) || pm.Map == null || pm.Map == Map.Internal )
					continue;

				if ( ( pm.PercorsoGuidato & Avviato ) == 0 )
				{
					// i personaggi nuovi arrivano a Britain, in Sosaria (Trammel), alla fine dell'introduzione
					if ( pm.Map == Map.Trammel && pm.GameTime.TotalHours < 10 )
					{
						pm.PercorsoGuidato |= Avviato;
						Benvenuto( pm );
					}
					continue;
				}

				if ( ( pm.PercorsoGuidato & Banca ) == 0 && pm.BankBox != null && pm.BankBox.Opened )
					Segna( pm, Banca );

				if ( ( pm.PercorsoGuidato & Guaritore ) == 0 && pm.Alive )
				{
					foreach ( Mobile m in pm.GetMobilesInRange( 3 ) )
					{
						if ( m is BaseHealer && m.Alive && pm.InLOS( m ) )
						{
							Segna( pm, Guaritore );
							break;
						}
					}
				}
			}
		}

		private static void Benvenuto( PlayerMobile pm )
		{
			pm.SendMessage( 0x59, "Benvenuto in Sosaria! Prima di partire all'avventura, tre tappe ti aiutano a orientarti, e ognuna ha una piccola ricompensa." );
			pm.SendMessage( 0x59, "Digita [percorso per vederle, insieme alla strada per il banchiere, il maestro e il guaritore più vicini." );
			Timer.DelayCall( TimeSpan.FromSeconds( 2 ), new TimerStateCallback( MostraGump ), pm );
		}

		private static void MostraGump( object o )
		{
			PlayerMobile pm = o as PlayerMobile;
			if ( pm != null && pm.NetState != null )
			{
				pm.CloseGump( typeof( PercorsoGump ) );
				pm.SendGump( new PercorsoGump( pm ) );
			}
		}

		/// <summary>Segna una tappa (chiamata anche dai maestri quando rispondono a «addestra»).</summary>
		public static void Segna( Mobile m, int tappa )
		{
			PlayerMobile pm = m as PlayerMobile;
			if ( !InCorso( pm ) || ( pm.PercorsoGuidato & Avviato ) == 0 || ( pm.PercorsoGuidato & tappa ) != 0 )
				return;

			pm.PercorsoGuidato |= tappa;
			Dai( pm, new Gold( OroTappa ) );
			string nome = tappa == Banca ? "la banca" : tappa == Maestro ? "il maestro" : "il guaritore";
			pm.SendMessage( 0x3F, "Tappa del percorso completata: {0}. Ricevi {1} monete d'oro.", nome, OroTappa );
			pm.PlaySound( 0x5B5 );

			if ( ( pm.PercorsoGuidato & Tutte ) == Tutte )
			{
				pm.PercorsoGuidato |= Premiato;
				Dai( pm, new Gold( OroFinale ) );
				double max = MyServerSettings.MaxInspirationMinutes();
				pm.InspirationMinutes = Math.Min( max > 0 ? max : IspirazioneFinale, pm.InspirationMinutes + IspirazioneFinale );
				pm.SendMessage( 0x35, "Percorso completato! Ricevi {0} monete d'oro e {1} minuti di ispirazione: imparerai più in fretta.", OroFinale, (int)IspirazioneFinale );
				pm.SendMessage( 0x35, "Ora sai dove tenere il tuo oro, come farti insegnare e dove tornare quando sei ferito. Buona avventura! ([guida per i consigli)" );
				pm.FixedParticles( 0x376A, 9, 32, 5005, EffectLayer.Waist );
				pm.PlaySound( 0x1F7 );
			}
			else
			{
				pm.SendMessage( 0x59, "Ancora {0} da fare: digita [percorso per vedere quali.", Mancanti( pm ) == 1 ? "una tappa" : Mancanti( pm ) + " tappe" );
			}
		}

		private static int Mancanti( PlayerMobile pm )
		{
			int n = 0;
			if ( ( pm.PercorsoGuidato & Banca ) == 0 ) n++;
			if ( ( pm.PercorsoGuidato & Maestro ) == 0 ) n++;
			if ( ( pm.PercorsoGuidato & Guaritore ) == 0 ) n++;
			return n;
		}

		private static void Dai( PlayerMobile pm, Item it )
		{
			if ( pm.Backpack == null || !pm.Backpack.TryDropItem( pm, it, false ) )
			{
				BankBox box = pm.BankBox;
				if ( box != null ) box.DropItem( it );
				else it.MoveToWorld( pm.Location, pm.Map );
			}
		}

		[Usage( "percorso" )]
		[Description( "Mostra le tappe del percorso del nuovo arrivato e la strada per banchiere, maestro e guaritore." )]
		public static void Percorso_OnCommand( CommandEventArgs e )
		{
			PlayerMobile pm = e.Mobile as PlayerMobile;
			if ( pm == null ) return;
			if ( ( pm.PercorsoGuidato & Escluso ) != 0 && pm.AccessLevel == AccessLevel.Player )
			{
				pm.SendMessage( "Il percorso del nuovo arrivato è per i personaggi creati da ora in poi. Digita [guida per i consigli." );
				return;
			}
			pm.CloseGump( typeof( PercorsoGump ) );
			pm.SendGump( new PercorsoGump( pm ) );
		}

		// ------------------------------------------------------------------ direzioni
		private static readonly string[] m_Direzioni = new string[] { "a nord", "a nord-est", "a est", "a sud-est", "a sud", "a sud-ovest", "a ovest", "a nord-ovest" };

		/// <summary>«a nord-est, circa 40 passi» verso il più vicino del tipo indicato (entro 250 passi), oppure null.</summary>
		public static string Strada( Mobile da, Type tipo, bool soloMaestri )
		{
			if ( da.Map == null || da.Map == Map.Internal ) return null;
			Mobile meglio = null;
			double dist = double.MaxValue;
			IPooledEnumerable eable = da.Map.GetMobilesInRange( da.Location, 250 );
			foreach ( Mobile m in eable )
			{
				if ( !tipo.IsAssignableFrom( m.GetType() ) || m.Deleted || !m.Alive ) continue;
				if ( soloMaestri )
				{
					BaseCreature bc = m as BaseCreature;
					if ( bc == null || !bc.CanTeach || bc.Controlled ) continue;
				}
				double d = da.GetDistanceToSqrt( m );
				if ( d < dist ) { dist = d; meglio = m; }
			}
			eable.Free();
			if ( meglio == null ) return null;
			if ( dist < 4 ) return "è qui accanto (" + meglio.Name + ")";
			int dir = (int)( da.GetDirectionTo( meglio ) & Direction.Mask );
			return String.Format( "{0}, circa {1} passi ({2})", m_Direzioni[dir % 8], (int)Math.Round( dist ), meglio.Name );
		}
	}

	public class PercorsoGump : Gump
	{
		public PercorsoGump( PlayerMobile pm ) : base( 60, 60 )
		{
			int stato = pm.PercorsoGuidato;
			AddPage( 0 );
			AddBackground( 0, 0, 470, 380, 9270 );
			AddAlphaRegion( 12, 12, 446, 356 );
			AddHtml( 20, 20, 430, 22, "<BASEFONT COLOR=#FFD700><CENTER>IL PERCORSO DEL NUOVO ARRIVATO</CENTER></BASEFONT>", false, false );

			string t = "<BASEFONT COLOR=#FFFFFF>Tre tappe per la prima ora. Ognuna vale 50 monete d'oro; finite tutte, ricevi 300 monete e 30 minuti di ispirazione.<BR><BR>";
			t += Riga( stato, PercorsoGuidato.Banca, "La banca",
				"Avvicinati a un banchiere e di' <B>banca</B> (o usa il menu contestuale). La cassetta di sicurezza custodisce oro e oggetti: quando muori, quello che è in banca non si perde mai.",
				PercorsoGuidato.Strada( pm, typeof( Banker ), false ) );
			t += Riga( stato, PercorsoGuidato.Maestro, "Il maestro",
				"Quasi tutti i mercanti insegnano il loro mestiere. Di' <B>addestra</B> vicino a uno di loro per sapere cosa insegna, e <B>addestra</B> più il nome dell'abilità (per esempio <I>addestra magia</I>) per il prezzo. Poi lascia l'oro sul maestro.",
				PercorsoGuidato.Strada( pm, typeof( BaseVendor ), true ) );
			t += Riga( stato, PercorsoGuidato.Guaritore, "Il guaritore",
				"Passa da un guaritore: resuscita chi è morto (anche il tuo fantasma), insegna Guarigione e vende le bende. Ricordati dove si trova.",
				PercorsoGuidato.Strada( pm, typeof( BaseHealer ), false ) );
			if ( ( stato & PercorsoGuidato.Premiato ) != 0 )
				t += "<BR><BASEFONT COLOR=#7FFF7F>Percorso completato. Buona avventura!</BASEFONT>";
			t += "<BR><BASEFONT COLOR=#AAAAAA>[guida: consigli per giocare · [principiante: la tua protezione</BASEFONT></BASEFONT>";
			AddHtml( 20, 48, 430, 300, t, false, true );
		}

		private static string Riga( int stato, int tappa, string titolo, string testo, string strada )
		{
			bool fatta = ( stato & tappa ) != 0;
			string s = ( fatta ? "<BASEFONT COLOR=#7FFF7F>[fatto] " : "<BASEFONT COLOR=#FFD700>[da fare] " ) + "<B>" + titolo + "</B></BASEFONT><BASEFONT COLOR=#FFFFFF><BR>" + testo;
			if ( !fatta && strada != null )
				s += "<BR><BASEFONT COLOR=#87CEEB>Il più vicino: " + strada + ".</BASEFONT><BASEFONT COLOR=#FFFFFF>";
			return s + "<BR><BR>";
		}
	}
}
