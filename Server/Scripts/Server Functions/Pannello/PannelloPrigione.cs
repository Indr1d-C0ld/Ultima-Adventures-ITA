using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Spells;

namespace Server.Misc
{
	/// <summary>
	/// Prigione dello staff, gestita dal pannello di amministrazione. Un personaggio messo in prigione viene
	/// portato nella cella (di base "Peter's Prison" su Serpent Island), non può lanciare incantesimi, combattere
	/// né usare il menu "sono bloccato"; allo scadere della pena torna dov'era. I detenuti sono salvati in
	/// Saves/Pannello/prigione.txt a ogni salvataggio del mondo (EventSink.WorldSave: il salvataggio automatico
	/// sposta l'intera cartella Saves fra le copie, quindi il file va riscritto ogni volta) e a ogni cambiamento,
	/// con una copia .bak; la pena continua dopo un riavvio.
	/// </summary>
	public static class PannelloPrigione
	{
		public class Detenuto
		{
			public Serial Serial;
			public DateTime Inizio, Fine;          // Fine = DateTime.MaxValue: senza scadenza
			public Map MappaOrigine;
			public Point3D Origine;
			public string Motivo = "", Autore = "";
		}

		private static readonly Dictionary<Serial, Detenuto> m_Detenuti = new Dictionary<Serial, Detenuto>();
		private static RegionePrigione m_Regione;

		public static Map Mappa { get { Map m = Map.Maps[PannelloConfig.Int( "PrigioneMappa", 3 )]; return m ?? Map.Malas; } }
		public static Point3D Cella { get { return new Point3D( PannelloConfig.Int( "PrigioneX", 1960 ), PannelloConfig.Int( "PrigioneY", 1326 ), 0 ); } }
		public static IEnumerable<Detenuto> Elenco { get { return m_Detenuti.Values; } }

		private static string File_ { get { return Path.Combine( Core.BaseDirectory, Path.Combine( "Saves", Path.Combine( "Pannello", "prigione.txt" ) ) ); } }

		public static void Initialize()
		{
			Carica();
			EventSink.WorldSave += new WorldSaveEventHandler( delegate( WorldSaveEventArgs e ) { Salva(); } );
			// la regione copre l'edificio della prigione (di base Peter's Prison: 1946,1310 27x25)
			int x = PannelloConfig.Int( "PrigioneAreaX", 1946 ), y = PannelloConfig.Int( "PrigioneAreaY", 1310 );
			int w = PannelloConfig.Int( "PrigioneAreaLarghezza", 27 ), h = PannelloConfig.Int( "PrigioneAreaAltezza", 25 );
			m_Regione = new RegionePrigione( Mappa, new Rectangle2D( x, y, w, h ) );
			m_Regione.Register();
			Timer.DelayCall( TimeSpan.FromSeconds( 30 ), TimeSpan.FromSeconds( 30 ), new TimerCallback( Controlla ) );
			EventSink.Login += new LoginEventHandler( delegate( LoginEventArgs e )
			{
				Detenuto d;
				if ( e.Mobile != null && m_Detenuti.TryGetValue( e.Mobile.Serial, out d ) )
					Timer.DelayCall( TimeSpan.FromSeconds( 3 ), new TimerCallback( delegate { Avvisa( e.Mobile, d ); } ) );
			} );
		}

		public static bool InPrigione( Mobile m ) { return m != null && m_Detenuti.ContainsKey( m.Serial ); }
		public static Detenuto Trova( Mobile m ) { Detenuto d; return m != null && m_Detenuti.TryGetValue( m.Serial, out d ) ? d : null; }

		private static void Avvisa( Mobile m, Detenuto d )
		{
			string quanto = d.Fine == DateTime.MaxValue ? "finché lo staff non deciderà di liberarti" : "per altri " + Durata( d.Fine - DateTime.UtcNow );
			m.SendMessage( 0x22, "Sei in prigione {0}. Motivo: {1}", quanto, d.Motivo.Length > 0 ? d.Motivo : "non indicato" );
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

		public static string Metti( Mobile m, double minuti, string motivo, string autore )
		{
			if ( m.AccessLevel > AccessLevel.Player ) throw new InvalidOperationException( "non si può imprigionare un membro dello staff" );
			Detenuto d;
			bool nuovo = !m_Detenuti.TryGetValue( m.Serial, out d );
			if ( nuovo )
			{
				d = new Detenuto();
				d.Serial = m.Serial;
				d.Inizio = DateTime.UtcNow;
				Posizione( m, out d.MappaOrigine, out d.Origine );
				m_Detenuti[m.Serial] = d;
			}
			d.Fine = minuti > 0 ? DateTime.UtcNow + TimeSpan.FromMinutes( minuti ) : DateTime.MaxValue;
			d.Motivo = motivo ?? ""; d.Autore = autore ?? "";

			if ( nuovo )
			{
				Map map = Mappa; Point3D c = Cella;
				Sposta( m, new Point3D( c.X, c.Y, TrovaZ( map, c.X, c.Y ) ), map, false );
				if ( m.NetState != null ) { m.FixedParticles( 0x376A, 9, 32, 5030, EffectLayer.Waist ); m.PlaySound( 0x204 ); }
			}
			if ( m.NetState != null ) Avvisa( m, d );
			Salva();
			return nuovo ? "messo in prigione" : "pena aggiornata";
		}

		public static bool Libera( Mobile m, bool scaduta )
		{
			Detenuto d;
			if ( m == null || !m_Detenuti.TryGetValue( m.Serial, out d ) ) return false;
			m_Detenuti.Remove( m.Serial );
			Map map = d.MappaOrigine;
			Point3D p = d.Origine;
			if ( map == null || map == Map.Internal ) { map = Map.Trammel; p = new Point3D( 2992, 1056, TrovaZ( Map.Trammel, 2992, 1056 ) ); }   // Britain (Sosaria), se l'origine non è valida
			Map ora; Point3D dove; Posizione( m, out ora, out dove );
			if ( m_Regione != null && ora == m_Regione.Map && m_Regione.Contains( dove ) )
				Sposta( m, p, map, false );
			if ( m.NetState != null )
				m.SendMessage( 0x3F, scaduta ? "La tua pena è terminata: sei di nuovo libero." : "Lo staff ti ha liberato dalla prigione." );
			Salva();
			return true;
		}

		private static void Controlla()
		{
			List<Detenuto> scaduti = new List<Detenuto>();
			foreach ( Detenuto d in m_Detenuti.Values )
				if ( d.Fine <= DateTime.UtcNow ) scaduti.Add( d );
			foreach ( Detenuto d in scaduti )
			{
				Mobile m = World.FindMobile( d.Serial );
				if ( m == null || m.Deleted ) { m_Detenuti.Remove( d.Serial ); Salva(); }
				else Libera( m, true );
			}
			// chi è scappato in qualche modo viene riportato in cella
			foreach ( Detenuto d in m_Detenuti.Values )
			{
				Mobile m = World.FindMobile( d.Serial );
				if ( m == null || m.NetState == null || m.Map == null || m.Map == Map.Internal ) continue;
				if ( m_Regione != null && !( m.Map == m_Regione.Map && m_Regione.Contains( m.Location ) ) )
				{
					Point3D c = Cella;
					Sposta( m, new Point3D( c.X, c.Y, TrovaZ( Mappa, c.X, c.Y ) ), Mappa, false );
					m.SendMessage( 0x22, "Non puoi lasciare la prigione prima della fine della pena." );
				}
			}
		}

		// ------------------------------------------------------------------ salvataggio
		private static void Salva()
		{
			try
			{
				Directory.CreateDirectory( Path.GetDirectoryName( File_ ) );
				StringBuilder sb = new StringBuilder();
				sb.Append( "# prigione v1: serial inizio fine mappa x y z motivo autore\n" );
				foreach ( Detenuto d in m_Detenuti.Values )
					sb.AppendFormat( CultureInfo.InvariantCulture, "{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\n", d.Serial.Value, d.Inizio.Ticks, d.Fine.Ticks,
						d.MappaOrigine != null ? d.MappaOrigine.MapID : -1, d.Origine.X, d.Origine.Y, d.Origine.Z, Pulisci( d.Motivo ), Pulisci( d.Autore ), "" );
				File.WriteAllText( File_ + ".tmp", sb.ToString(), Encoding.UTF8 );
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
			string file = File_;
			if ( !File.Exists( file ) || !Leggi( file ) )
			{
				if ( File.Exists( File_ + ".bak" ) && Leggi( File_ + ".bak" ) )
					Console.WriteLine( "Prigione: usata la copia di riserva {0}", File_ + ".bak" );
			}
			if ( m_Detenuti.Count > 0 ) Console.WriteLine( "Prigione: {0} detenuti", m_Detenuti.Count );
		}

		/// <summary>Legge il registro riga per riga: una riga rovinata non fa perdere le altre.</summary>
		private static bool Leggi( string file )
		{
			string[] righe;
			try { righe = File.ReadAllLines( file, Encoding.UTF8 ); }
			catch ( Exception e ) { Console.WriteLine( "Prigione: lettura di {0} non riuscita: {1}", file, e.Message ); return false; }

			int errori = 0;
			foreach ( string riga in righe )
			{
				if ( riga.Length == 0 || riga[0] == '#' ) continue;
				try
				{
					string[] c = riga.Split( '\t' );
					if ( c.Length < 9 ) { errori++; continue; }
					Detenuto d = new Detenuto();
					d.Serial = (Serial)int.Parse( c[0], CultureInfo.InvariantCulture );
					d.Inizio = new DateTime( long.Parse( c[1], CultureInfo.InvariantCulture ) );
					d.Fine = new DateTime( long.Parse( c[2], CultureInfo.InvariantCulture ) );
					int mid = int.Parse( c[3], CultureInfo.InvariantCulture );
					d.MappaOrigine = mid >= 0 && mid < Map.Maps.Length ? Map.Maps[mid] : null;
					d.Origine = new Point3D( int.Parse( c[4], CultureInfo.InvariantCulture ), int.Parse( c[5], CultureInfo.InvariantCulture ), int.Parse( c[6], CultureInfo.InvariantCulture ) );
					d.Motivo = c[7]; d.Autore = c[8];
					m_Detenuti[d.Serial] = d;
				}
				catch { errori++; }
			}
			if ( errori > 0 ) Console.WriteLine( "Prigione: {0} righe illeggibili in {1}", errori, file );
			return true;
		}

	}

	/// <summary>Regione della prigione: niente magia, niente combattimento, niente fuga dal menu di aiuto.</summary>
	public class RegionePrigione : Region
	{
		public RegionePrigione( Map map, Rectangle2D area ) : base( "Prigione dello staff", map, 200, area ) { }

		private static bool Detenuto( Mobile m ) { return m != null && m.AccessLevel == AccessLevel.Player; }

		public override bool OnBeginSpellCast( Mobile m, ISpell s )
		{
			if ( Detenuto( m ) ) { m.SendMessage( 0x22, "In prigione la magia non funziona." ); return false; }
			return base.OnBeginSpellCast( m, s );
		}

		public override bool AllowHarmful( Mobile from, Mobile target ) { return !Detenuto( from ) && base.AllowHarmful( from, target ); }
		public override bool CanUseStuckMenu( Mobile m ) { return !Detenuto( m ) && base.CanUseStuckMenu( m ); }
		public override bool AllowHousing( Mobile from, Point3D p ) { return false; }

		public override void OnEnter( Mobile m )
		{
			if ( Detenuto( m ) && !PannelloPrigione.InPrigione( m ) && m.Player )
				m.SendMessage( 0x22, "Sei entrato nella prigione dello staff." );
		}
	}
}
