using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Server;
using Server.Accounting;
using Server.Items;
using Server.Mobiles;
using Server.Regions;
using Server.Spells;

namespace Server.Misc
{
	/// <summary>
	/// Prigione dello staff, gestita dal pannello di amministrazione (di base su Serpent Island, in una copia isolata
	/// del carcere di Peter lontana da quella dove si svolge l'introduzione).
	/// - La pena vale per l'ACCOUNT: ogni personaggio dell'account che entra in gioco finisce in cella
	///   (prima bastava usare un altro personaggio).
	/// - La durata scorre solo mentre l'account è in gioco (prima bastava aspettare disconnessi).
	/// - La regione è di tipo Jail, il tipo che il gioco già controlla: niente Bracciale del Vincolo, Sacchetto
	///   dell'Invio, viaggi magici, cancellazione del personaggio. Chi esce dalla regione in qualunque modo
	///   (portale di un complice, ...) viene riportato subito in cella (OnExit), non più dopo 30 secondi.
	/// - Allo scadere ogni personaggio torna dov'era.
	/// Registro: Saves/Pannello/prigione.txt, riscritto a ogni salvataggio del mondo e a ogni cambiamento,
	/// con copia .bak e lettura riga per riga.
	/// </summary>
	public static class PannelloPrigione
	{
		public class Origine
		{
			public Serial Serial;
			public long Creato;                 // CreationTime.Ticks: un serial riusato da un personaggio nuovo non eredita la pena
			public Map Mappa;
			public Point3D Punto;
		}

		public class Detenuto
		{
			public string Account = "";
			public Serial Serial;                // il personaggio imprigionato dal pannello (per l'elenco)
			public DateTime Inizio;
			public TimeSpan Residuo;             // TimeSpan.MaxValue = senza scadenza; scorre solo con l'account in gioco
			public string Motivo = "", Autore = "";
			public Dictionary<int, Origine> Origini = new Dictionary<int, Origine>();

			public bool SenzaScadenza { get { return Residuo == TimeSpan.MaxValue; } }
			/// <summary>Fine stimata se l'account restasse in gioco da adesso.</summary>
			public DateTime Fine { get { return SenzaScadenza ? DateTime.MaxValue : DateTime.UtcNow + Residuo; } }
			public Map MappaOrigine { get { Origine o; return Origini.TryGetValue( Serial.Value, out o ) ? o.Mappa : null; } }
			public Point3D Origine_ { get { Origine o; return Origini.TryGetValue( Serial.Value, out o ) ? o.Punto : Point3D.Zero; } }
		}

		private static readonly Dictionary<string, Detenuto> m_Detenuti = new Dictionary<string, Detenuto>( StringComparer.OrdinalIgnoreCase );
		private static RegionePrigione m_Regione;
		private static Map m_Mappa;
		private static DateTime m_UltimoControllo = DateTime.UtcNow;

		/// <summary>Mappa della cella: letta all'avvio, insieme all'area (una mappa cambiata a server acceso
		/// manderebbe i detenuti fuori dalla regione).</summary>
		public static Map Mappa
		{
			get
			{
				if ( m_Mappa != null ) return m_Mappa;
				int id = PannelloConfig.Int( "PrigioneMappa", 3 );
				Map m = id >= 0 && id < Map.Maps.Length ? Map.Maps[id] : null;
				return m == null || m == Map.Internal ? Map.Malas : m;
			}
		}

		/// <summary>La cella; se è fuori dall'area della prigione si usa il centro dell'area.</summary>
		public static Point3D Cella
		{
			get
			{
				Point3D c = new Point3D( PannelloConfig.Int( "PrigioneX", 2296 ), PannelloConfig.Int( "PrigioneY", 1333 ), 0 );
				if ( m_Regione != null && !m_Regione.Contains( c ) && m_Regione.Area.Length > 0 )
				{
					Rectangle3D r = m_Regione.Area[0];
					c = new Point3D( r.Start.X + r.Width / 2, r.Start.Y + r.Height / 2, 0 );
				}
				return c;
			}
		}

		public static IEnumerable<Detenuto> Elenco { get { return m_Detenuti.Values; } }

		private static string File_ { get { return Path.Combine( Core.BaseDirectory, Path.Combine( "Saves", Path.Combine( "Pannello", "prigione.txt" ) ) ); } }

		public static void Initialize()
		{
			m_Mappa = null;
			m_Mappa = Mappa;
			// di base: una copia isolata e inutilizzata del carcere di Peter, a est (2285,1321 24x22). Il carcere di Peter
			// (1946,1310) è la stanza dell'introduzione dei personaggi nuovi: i detenuti non devono stare lì.
			int x = PannelloConfig.Int( "PrigioneAreaX", 2285 ), y = PannelloConfig.Int( "PrigioneAreaY", 1321 );
			int w = PannelloConfig.Int( "PrigioneAreaLarghezza", 24 ), h = PannelloConfig.Int( "PrigioneAreaAltezza", 22 );
			m_Regione = new RegionePrigione( m_Mappa, new Rectangle2D( x, y, w, h ) );
			m_Regione.Register();

			Carica();
			TogliOrfani();

			EventSink.WorldSave += new WorldSaveEventHandler( delegate( WorldSaveEventArgs e ) { Salva(); } );
			EventSink.Login += new LoginEventHandler( delegate( LoginEventArgs e )
			{
				Detenuto d = Trova( e.Mobile );
				if ( d == null ) return;
				Mobile m = e.Mobile;
				Imprigiona( d, m );
				Timer.DelayCall( TimeSpan.FromSeconds( 3 ), new TimerCallback( delegate { if ( Trova( m ) != null ) Avvisa( m, Trova( m ) ); } ) );
			} );
			m_UltimoControllo = DateTime.UtcNow;
			Timer.DelayCall( TimeSpan.FromSeconds( 5 ), TimeSpan.FromSeconds( 5 ), new TimerCallback( Controlla ) );
		}

		private static string NomeAccount( Mobile m )
		{
			Account a = m != null ? m.Account as Account : null;
			return a != null ? a.Username : null;
		}

		public static bool AccountInPrigione( IAccount a ) { return a != null && m_Detenuti.ContainsKey( a.Username ); }
		public static bool InPrigione( Mobile m ) { return Trova( m ) != null; }

		public static Detenuto Trova( Mobile m )
		{
			string a = NomeAccount( m );
			Detenuto d;
			return a != null && m.AccessLevel == AccessLevel.Player && m_Detenuti.TryGetValue( a, out d ) ? d : null;
		}

		private static void Avvisa( Mobile m, Detenuto d )
		{
			string quanto = d.SenzaScadenza ? "finché lo staff non deciderà di liberarti" : "per altri " + Durata( d.Residuo ) + " di gioco";
			m.SendMessage( 0x22, "Sei in prigione {0}. Motivo: {1}", quanto, d.Motivo.Length > 0 ? d.Motivo : "non indicato" );
			m.SendMessage( 0x22, "La pena vale per tutti i personaggi dell'account e scorre solo mentre sei in gioco." );
		}

		public static string Durata( TimeSpan t )
		{
			if ( t.TotalMinutes < 1 ) return "meno di un minuto";
			if ( t.TotalHours < 1 ) return String.Format( "{0} minuti", (int)Math.Ceiling( t.TotalMinutes ) );
			if ( t.TotalDays < 1 ) return String.Format( "{0} ore e {1} minuti", (int)t.TotalHours, t.Minutes );
			return String.Format( "{0} giorni e {1} ore", (int)t.TotalDays, t.Hours );
		}

		/// <summary>Posizione reale del personaggio (anche se è disconnesso).</summary>
		public static void Posizione( Mobile m, out Map map, out Point3D p )
		{
			if ( m.Map == null || m.Map == Map.Internal ) { map = m.LogoutMap; p = m.LogoutLocation; }
			else { map = m.Map; p = m.Location; }
		}

		/// <summary>Sposta un personaggio, anche disconnesso (in quel caso cambia il punto in cui ricomparirà).</summary>
		public static void Sposta( Mobile m, Point3D p, Map map, bool animali )
		{
			if ( m.Map == null || m.Map == Map.Internal )
			{
				m.LogoutLocation = p; m.LogoutMap = map;
				return;
			}
			if ( animali ) BaseCreature.TeleportPets( m, p, map );
			m.MoveToWorld( p, map );
		}

		/// <summary>Trova un'altezza su cui stare in piedi: preferisce la più bassa (pianterreno), ignora i tetti irraggiungibili.</summary>
		public static int TrovaZ( Map map, int x, int y )
		{
			List<int> c = new List<int>();
			c.Add( map.GetAverageZ( x, y ) );
			foreach ( StaticTile t in map.Tiles.GetStaticTiles( x, y, true ) )
				c.Add( t.Z + t.Height );
			c.Sort();
			foreach ( int z in c )
				if ( map.CanFit( x, y, z, 16, false, false, true ) )
					return z;
			return c.Count > 1 ? c[1] : c[0];
		}

		private static bool DentroLaPrigione( Mobile m )
		{
			Map map; Point3D p; Posizione( m, out map, out p );
			return m_Regione != null && map == m_Regione.Map && m_Regione.Contains( p );
		}

		private static void InCella( Mobile m )
		{
			Map map = Mappa; Point3D c = Cella;
			Sposta( m, new Point3D( c.X, c.Y, TrovaZ( map, c.X, c.Y ) ), map, false );
		}

		/// <summary>Porta in cella un personaggio dell'account, ricordando da dove veniva (la prima volta).</summary>
		private static void Imprigiona( Detenuto d, Mobile m )
		{
			if ( m == null || m.Deleted || m.AccessLevel > AccessLevel.Player ) return;
			Origine o;
			if ( !d.Origini.TryGetValue( m.Serial.Value, out o ) || o.Creato != CreatoDi( m ) )
			{
				o = new Origine();
				o.Serial = m.Serial; o.Creato = CreatoDi( m );
				Posizione( m, out o.Mappa, out o.Punto );
				if ( m_Regione != null && o.Mappa == m_Regione.Map && m_Regione.Contains( o.Punto ) ) { o.Mappa = null; }  // era già dentro: all'uscita va a Britain
				d.Origini[m.Serial.Value] = o;
			}
			if ( !DentroLaPrigione( m ) )
			{
				InCella( m );
				if ( m.NetState != null ) { m.FixedParticles( 0x376A, 9, 32, 5030, EffectLayer.Waist ); m.PlaySound( 0x204 ); }
			}
		}

		private static long CreatoDi( Mobile m )
		{
			PlayerMobile pm = m as PlayerMobile;
			return pm != null ? pm.CreationTime.Ticks : 0;
		}

		public static string Metti( Mobile m, double minuti, string motivo, string autore )
		{
			if ( m.AccessLevel > AccessLevel.Player ) throw new InvalidOperationException( "non si può imprigionare un membro dello staff" );
			Account a = m.Account as Account;
			if ( a == null ) throw new InvalidOperationException( "il personaggio non ha un account" );
			Detenuto d;
			bool nuovo = !m_Detenuti.TryGetValue( a.Username, out d );
			if ( nuovo )
			{
				d = new Detenuto();
				d.Account = a.Username;
				d.Inizio = DateTime.UtcNow;
				m_Detenuti[a.Username] = d;
			}
			d.Serial = m.Serial;
			d.Residuo = minuti > 0 ? TimeSpan.FromMinutes( minuti ) : TimeSpan.MaxValue;
			d.Motivo = motivo ?? ""; d.Autore = autore ?? "";

			Imprigiona( d, m );
			for ( int i = 0; i < a.Length; i++ )
				if ( a[i] != null && a[i] != m && a[i].NetState != null )
					Imprigiona( d, a[i] );      // gli altri personaggi collegati; quelli scollegati all'accesso

			for ( int i = 0; i < a.Length; i++ )
				if ( a[i] != null && a[i].NetState != null ) Avvisa( a[i], d );
			Salva();
			return nuovo ? "messo in prigione (vale per tutto l'account " + a.Username + ")" : "pena aggiornata";
		}

		public static bool Libera( Mobile m, bool scaduta )
		{
			string a = NomeAccount( m );
			return a != null && LiberaAccount( a, scaduta );
		}

		public static bool LiberaAccount( string account, bool scaduta )
		{
			Detenuto d;
			if ( account == null || !m_Detenuti.TryGetValue( account, out d ) ) return false;
			m_Detenuti.Remove( account );
			foreach ( Origine o in d.Origini.Values )
			{
				Mobile m = World.FindMobile( o.Serial );
				if ( m == null || m.Deleted || CreatoDi( m ) != o.Creato || NomeAccount( m ) == null || !Insensitive.Equals( NomeAccount( m ), account ) ) continue;
				Map map = o.Mappa;
				Point3D p = o.Punto;
				if ( map == null || map == Map.Internal ) { map = Map.Trammel; p = new Point3D( 2992, 1056, TrovaZ( Map.Trammel, 2992, 1056 ) ); }   // Britain (Sosaria), se l'origine non è valida
				if ( DentroLaPrigione( m ) )
					Sposta( m, p, map, false );
				if ( m.NetState != null )
					m.SendMessage( 0x3F, scaduta ? "La tua pena è terminata: sei di nuovo libero." : "Lo staff ti ha liberato dalla prigione." );
			}
			Salva();
			return true;
		}

		/// <summary>Riporta subito in cella chi è uscito dalla regione (chiamata da RegionePrigione.OnExit).</summary>
		public static void Riporta( Mobile m )
		{
			Detenuto d = Trova( m );
			if ( d == null || m.Deleted || m.Map == null || m.Map == Map.Internal || DentroLaPrigione( m ) ) return;
			Imprigiona( d, m );
			m.SendMessage( 0x22, "Non puoi lasciare la prigione prima della fine della pena." );
		}

		private static void Controlla()
		{
			DateTime ora = DateTime.UtcNow;
			TimeSpan passato = ora - m_UltimoControllo;
			m_UltimoControllo = ora;
			if ( passato < TimeSpan.Zero || passato > TimeSpan.FromMinutes( 5 ) ) passato = TimeSpan.Zero;   // orologio spostato o server fermo

			List<string> scaduti = new List<string>();
			List<string> orfani = new List<string>();
			foreach ( Detenuto d in m_Detenuti.Values )
			{
				Account a = Accounts.GetAccount( d.Account ) as Account;
				if ( a == null ) { orfani.Add( d.Account ); continue; }
				bool inGioco = false;
				for ( int i = 0; i < a.Length; i++ )
				{
					Mobile m = a[i];
					if ( m == null || m.NetState == null ) continue;
					inGioco = true;
					if ( m.AccessLevel == AccessLevel.Player && !DentroLaPrigione( m ) )
						Riporta( m );      // rete di sicurezza: nessuna via d'uscita dimenticata
				}
				if ( inGioco && !d.SenzaScadenza )
				{
					d.Residuo -= passato;
					if ( d.Residuo <= TimeSpan.Zero ) scaduti.Add( d.Account );
				}
			}
			foreach ( string s in orfani ) { m_Detenuti.Remove( s ); }
			if ( orfani.Count > 0 ) Salva();
			foreach ( string s in scaduti ) LiberaAccount( s, true );
		}

		/// <summary>Record di account cancellati o senza più personaggi validi.</summary>
		private static void TogliOrfani()
		{
			List<string> via = new List<string>();
			foreach ( Detenuto d in m_Detenuti.Values )
			{
				if ( Accounts.GetAccount( d.Account ) == null ) { via.Add( d.Account ); continue; }
				List<int> morti = new List<int>();
				foreach ( Origine o in d.Origini.Values )
				{
					Mobile m = World.FindMobile( o.Serial );
					if ( m == null || m.Deleted || CreatoDi( m ) != o.Creato ) morti.Add( o.Serial.Value );
				}
				foreach ( int s in morti ) d.Origini.Remove( s );
			}
			foreach ( string s in via ) m_Detenuti.Remove( s );
			if ( via.Count > 0 ) Console.WriteLine( "Prigione: {0} record di account inesistenti rimossi", via.Count );
		}

		// ------------------------------------------------------------------ salvataggio
		private static void Salva()
		{
			try
			{
				Directory.CreateDirectory( Path.GetDirectoryName( File_ ) );
				StringBuilder sb = new StringBuilder();
				sb.Append( "# prigione v2: A account serial inizio residuo(-1=senza scadenza) motivo autore / O account serial creato mappa x y z\n" );
				foreach ( Detenuto d in m_Detenuti.Values )
				{
					sb.AppendFormat( CultureInfo.InvariantCulture, "A\t{0}\t{1}\t{2}\t{3}\t{4}\t{5}\n", Pulisci( d.Account ), d.Serial.Value, d.Inizio.Ticks,
						d.SenzaScadenza ? -1 : d.Residuo.Ticks, Pulisci( d.Motivo ), Pulisci( d.Autore ) );
					foreach ( Origine o in d.Origini.Values )
						sb.AppendFormat( CultureInfo.InvariantCulture, "O\t{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\n", Pulisci( d.Account ), o.Serial.Value, o.Creato,
							o.Mappa != null ? o.Mappa.MapID : -1, o.Punto.X, o.Punto.Y, o.Punto.Z );
				}
				File.WriteAllText( File_ + ".tmp", sb.ToString(), new UTF8Encoding( false ) );
				if ( File.Exists( File_ ) )
				{
					if ( File.Exists( File_ + ".bak" ) ) File.Delete( File_ + ".bak" );
					File.Move( File_, File_ + ".bak" );
				}
				File.Move( File_ + ".tmp", File_ );
			}
			catch ( Exception e ) { Console.WriteLine( "Prigione: salvataggio non riuscito: {0}", e.Message ); }
		}

		private static string Pulisci( string s ) { return ( s ?? "" ).Replace( '\t', ' ' ).Replace( '\n', ' ' ).Replace( '\r', ' ' ); }

		private static void Carica()
		{
			// il file principale; se manca o è illeggibile, la copia precedente (.bak)
			if ( !File.Exists( File_ ) || !Leggi( File_ ) )
			{
				if ( File.Exists( File_ + ".bak" ) && Leggi( File_ + ".bak" ) )
					Console.WriteLine( "Prigione: usata la copia di riserva {0}", File_ + ".bak" );
			}
			if ( m_Detenuti.Count > 0 ) Console.WriteLine( "Prigione: {0} account in prigione", m_Detenuti.Count );
		}

		private static Map MappaDa( string s )
		{
			int mid = int.Parse( s, CultureInfo.InvariantCulture );
			return mid >= 0 && mid < Map.Maps.Length ? Map.Maps[mid] : null;
		}

		private static int I( string s ) { return int.Parse( s, CultureInfo.InvariantCulture ); }
		private static long L( string s ) { return long.Parse( s, CultureInfo.InvariantCulture ); }

		/// <summary>Legge il registro riga per riga: una riga rovinata non fa perdere le altre. Capisce anche
		/// il formato v1 (un personaggio per riga, con la data di fine).</summary>
		private static bool Leggi( string file )
		{
			string[] righe;
			try { righe = File.ReadAllLines( file, Encoding.UTF8 ); }
			catch ( Exception e ) { Console.WriteLine( "Prigione: lettura di {0} non riuscita: {1}", file, e.Message ); return false; }

			int errori = 0;
			foreach ( string r0 in righe )
			{
				string riga = r0.TrimStart( '﻿' );
				if ( riga.Length == 0 || riga[0] == '#' ) continue;
				try
				{
					string[] c = riga.Split( '\t' );
					if ( c[0] == "A" && c.Length >= 7 )
					{
						Detenuto d = new Detenuto();
						d.Account = c[1]; d.Serial = (Serial)I( c[2] ); d.Inizio = new DateTime( L( c[3] ) );
						long res = L( c[4] );
						d.Residuo = res < 0 ? TimeSpan.MaxValue : new TimeSpan( res );
						d.Motivo = c[5]; d.Autore = c[6];
						Detenuto vecchio;
						if ( m_Detenuti.TryGetValue( d.Account, out vecchio ) ) d.Origini = vecchio.Origini;
						m_Detenuti[d.Account] = d;
					}
					else if ( c[0] == "O" && c.Length >= 8 )
					{
						Detenuto d;
						if ( !m_Detenuti.TryGetValue( c[1], out d ) ) { d = new Detenuto(); d.Account = c[1]; m_Detenuti[c[1]] = d; }
						Origine o = new Origine();
						o.Serial = (Serial)I( c[2] ); o.Creato = L( c[3] ); o.Mappa = MappaDa( c[4] );
						o.Punto = new Point3D( I( c[5] ), I( c[6] ), I( c[7] ) );
						d.Origini[o.Serial.Value] = o;
					}
					else if ( c.Length >= 9 && char.IsDigit( c[0][0] ) )
					{
						// formato v1: serial inizio fine mappa x y z motivo autore
						Mobile m = World.FindMobile( (Serial)I( c[0] ) );
						string acc = NomeAccount( m );
						if ( acc == null ) { errori++; continue; }
						DateTime fine = new DateTime( L( c[2] ) );
						Detenuto d = new Detenuto();
						d.Account = acc; d.Serial = m.Serial; d.Inizio = new DateTime( L( c[1] ) );
						d.Residuo = fine == DateTime.MaxValue ? TimeSpan.MaxValue : ( fine > DateTime.UtcNow ? fine - DateTime.UtcNow : TimeSpan.Zero );
						d.Motivo = c[7]; d.Autore = c[8];
						Origine o = new Origine();
						o.Serial = m.Serial; o.Creato = CreatoDi( m ); o.Mappa = MappaDa( c[3] );
						o.Punto = new Point3D( I( c[4] ), I( c[5] ), I( c[6] ) );
						d.Origini[o.Serial.Value] = o;
						m_Detenuti[acc] = d;
					}
					else errori++;
				}
				catch { errori++; }
			}
			if ( errori > 0 ) Console.WriteLine( "Prigione: {0} righe illeggibili in {1}", errori, file );
			return true;
		}
	}

	/// <summary>Regione della prigione. Deriva da Jail: il gioco blocca già lì Bracciale del Vincolo, Sacchetto
	/// dell'Invio, viaggi magici e cancellazione del personaggio. In più: niente magia, combattimento, fuga dal
	/// menu di aiuto; chi esce viene riportato in cella; i giocatori liberi non possono entrare a piedi.</summary>
	public class RegionePrigione : Jail
	{
		public RegionePrigione( Map map, Rectangle2D area ) : base( "Prigione dello staff", map, 200, area ) { }

		private static bool Giocatore( Mobile m ) { return m != null && m.Player && m.AccessLevel == AccessLevel.Player; }

		public override bool OnBeginSpellCast( Mobile m, ISpell s )
		{
			if ( Giocatore( m ) ) { m.SendMessage( 0x22, "In prigione la magia non funziona." ); return false; }
			return base.OnBeginSpellCast( m, s );
		}

		public override bool AllowHarmful( Mobile from, Mobile target ) { return !Giocatore( from ) && base.AllowHarmful( from, target ); }
		public override bool CanUseStuckMenu( Mobile m ) { return !Giocatore( m ) && base.CanUseStuckMenu( m ); }
		public override bool AllowHousing( Mobile from, Point3D p ) { return false; }

		public override bool OnMoveInto( Mobile m, Direction d, Point3D newLocation, Point3D oldLocation )
		{
			// un complice non entra a piedi a portare oggetti o aprire portali dall'interno
			if ( Giocatore( m ) && !PannelloPrigione.InPrigione( m ) )
			{
				m.SendMessage( 0x22, "La prigione dello staff è chiusa ai visitatori." );
				return false;
			}
			return base.OnMoveInto( m, d, newLocation, oldLocation );
		}

		public override void OnExit( Mobile m )
		{
			base.OnExit( m );
			if ( Giocatore( m ) && PannelloPrigione.InPrigione( m ) )
				Timer.DelayCall( TimeSpan.Zero, new TimerCallback( delegate { PannelloPrigione.Riporta( m ); } ) );
		}
	}
}
