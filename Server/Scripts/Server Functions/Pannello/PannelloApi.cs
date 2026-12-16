using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using Server;
using Server.Accounting;
using Server.Engines.Help;
using Server.Guilds;
using Server.Items;
using Server.Mobiles;
using Server.Multis;
using Server.Network;

namespace Server.Misc
{
	/// <summary>
	/// API interna per il pannello di amministrazione. Ascolta SOLO su 127.0.0.1 (porta PannelloApiPorta, 2595)
	/// e richiede l'intestazione X-Token uguale al contenuto di Data/pannello-token.txt (creato dal pannello).
	/// Le richieste vengono eseguite sul thread principale del gioco: il listener HTTP le mette in coda e
	/// un Timer le esegue, poi risponde. Risposte JSON; azioni con POST form-urlencoded.
	/// </summary>
	public static class PannelloApi
	{
		private class Lavoro
		{
			public string Percorso;
			public NameValueCollection Parametri;
			public string Risultato;
			public int Codice = 200;
			public ManualResetEvent Fatto = new ManualResetEvent( false );
			public bool Iniziato, Annullato;      // protetti da lock( this )
		}

		private static readonly Queue<Lavoro> m_Coda = new Queue<Lavoro>();
		private static HttpListener m_Listener;
		private static string m_Token;
		private static readonly DateTime m_Avvio = DateTime.UtcNow;
		private static DateTime m_UltimoSalvataggio = DateTime.MinValue;

		public static void Initialize()
		{
			string file = Path.Combine( Core.BaseDirectory, Path.Combine( "Data", "pannello-token.txt" ) );
			if ( !File.Exists( file ) )
				return; // nessun pannello configurato

			m_Token = File.ReadAllText( file ).Trim();
			if ( m_Token.Length < 16 )
				return;

			EventSink.WorldSave += new WorldSaveEventHandler( delegate( WorldSaveEventArgs e ) { m_UltimoSalvataggio = DateTime.UtcNow; } );

			int porta = PannelloConfig.Int( "PannelloApiPorta", 2595 );
			try
			{
				m_Listener = new HttpListener();
				m_Listener.Prefixes.Add( String.Format( "http://127.0.0.1:{0}/", porta ) );
				m_Listener.Start();
				Thread t = new Thread( Ascolta );
				t.IsBackground = true;
				t.Name = "Pannello API";
				t.Start();
				Timer.DelayCall( TimeSpan.FromMilliseconds( 50 ), TimeSpan.FromMilliseconds( 50 ), new TimerCallback( Esegui ) );
				Console.WriteLine( "Pannello: API interna attiva su 127.0.0.1:{0}", porta );
			}
			catch ( Exception e )
			{
				Console.WriteLine( "Pannello: impossibile avviare l'API interna: {0}", e.Message );
			}
		}

		// ------------------------------------------------------------------ thread HTTP
		private static void Ascolta()
		{
			while ( m_Listener != null && m_Listener.IsListening )
			{
				HttpListenerContext ctx;
				try { ctx = m_Listener.GetContext(); }
				catch { break; }
				ThreadPool.QueueUserWorkItem( new WaitCallback( Gestisci ), ctx );
			}
		}

		private static void Gestisci( object o )
		{
			HttpListenerContext ctx = (HttpListenerContext)o;
			int codice = 200;
			string corpo;
			try
			{
				if ( ctx.Request.Headers["X-Token"] != m_Token )
				{
					codice = 403; corpo = "{\"ok\":false,\"errore\":\"token non valido\"}";
				}
				else
				{
					NameValueCollection p = new NameValueCollection( ctx.Request.QueryString );
					if ( ctx.Request.HttpMethod == "POST" )
					{
						string testo;
						using ( StreamReader r = new StreamReader( ctx.Request.InputStream, Encoding.UTF8 ) )
							testo = r.ReadToEnd();
						p.Add( System.Web.HttpUtility.ParseQueryString( testo, Encoding.UTF8 ) );
					}

					Lavoro l = new Lavoro();
					l.Percorso = ctx.Request.Url.AbsolutePath.Trim( '/' );
					l.Parametri = p;
					lock ( m_Coda ) m_Coda.Enqueue( l );

					bool scaduto = false;
					if ( !l.Fatto.WaitOne( 15000 ) )
					{
						lock ( l )
						{
							// non ancora iniziato: lo si annulla, così non verrà eseguito più tardi
							// (prima un'azione scaduta veniva eseguita lo stesso: ripetendola, un dono d'oro diventava doppio)
							if ( !l.Iniziato ) { l.Annullato = true; scaduto = true; }
						}
						if ( !scaduto )
							l.Fatto.WaitOne();    // già in esecuzione: si aspetta l'esito vero
					}
					if ( scaduto )
					{
						codice = 504; corpo = "{\"ok\":false,\"errore\":\"il server di gioco non ha risposto in tempo: azione annullata, non eseguita\"}";
					}
					else
					{
						codice = l.Codice; corpo = l.Risultato;
					}
				}
			}
			catch ( Exception e )
			{
				codice = 500; corpo = "{\"ok\":false,\"errore\":" + Json.Str( e.Message ) + "}";
			}

			try
			{
				byte[] b = Encoding.UTF8.GetBytes( corpo );
				ctx.Response.StatusCode = codice;
				ctx.Response.ContentType = "application/json; charset=utf-8";
				ctx.Response.ContentLength64 = b.Length;
				ctx.Response.OutputStream.Write( b, 0, b.Length );
				ctx.Response.OutputStream.Close();
			}
			catch { }
		}

		// ------------------------------------------------------------------ thread del gioco
		private static void Esegui()
		{
			for ( int n = 0; n < 20; n++ )
			{
				Lavoro l;
				lock ( m_Coda )
				{
					if ( m_Coda.Count == 0 ) return;
					l = m_Coda.Dequeue();
				}

				lock ( l )
				{
					if ( l.Annullato ) continue;
					l.Iniziato = true;
				}

				try { l.Risultato = Instrada( l.Percorso, l.Parametri ); }
				catch ( RichiestaErrata e ) { l.Codice = 400; l.Risultato = "{\"ok\":false,\"errore\":" + Json.Str( e.Message ) + "}"; }
				catch ( Exception e ) { l.Codice = 500; l.Risultato = "{\"ok\":false,\"errore\":" + Json.Str( e.GetType().Name + ": " + e.Message ) + "}"; Console.WriteLine( "Pannello API: {0}", e ); }

				l.Fatto.Set();
			}
		}

		private class RichiestaErrata : Exception { public RichiestaErrata( string m ) : base( m ) { } }

		private static string Instrada( string percorso, NameValueCollection p )
		{
			switch ( percorso )
			{
				case "stato": return Stato();
				case "giocatori": return Giocatori();
				case "personaggio": return Personaggio( p );
				case "account": return ElencoAccount();
				case "mondo": return Mondo();
				case "luoghi": return Luoghi();
				case "oggetti-mappa": return OggettiMappa( p );
				case "pagine": return Pagine();
				case "prigione": return Prigione();
				case "impostazioni": return Impostazioni();
				case "ricarica-impostazioni": PannelloConfig.Ricarica(); return Ok( "impostazioni ricaricate" );
				case "azione": return Azione( p );
				case "arresta": return Arresta();
				case "cronaca": return Cronaca( p );
				case "contenuto": return Contenuto( p );
				case "salvataggi-automatici": return SalvataggiAutomatici( p );
				default: throw new RichiestaErrata( "percorso sconosciuto: " + percorso );
			}
		}

		// ------------------------------------------------------------------ letture
		private static string Stato()
		{
			Json j = new Json();
			Process pr = Process.GetCurrentProcess();
			int online = 0, staff = 0;
			foreach ( NetState ns in NetState.Instances )
				if ( ns.Mobile != null ) { online++; if ( ns.Mobile.AccessLevel > AccessLevel.Player ) staff++; }

			j.Ogg();
			j.K( "ok" ).B( true );
			j.K( "nome" ).S( MyServerSettings.ServerName() );
			j.K( "avvio" ).S( m_Avvio.ToString( "o" ) );
			j.K( "uptime_s" ).N( (long)( DateTime.UtcNow - m_Avvio ).TotalSeconds );
			j.K( "online" ).N( online );
			j.K( "staff_online" ).N( staff );
			j.K( "connessioni" ).N( NetState.Instances.Count );
			j.K( "mobili" ).N( World.Mobiles.Count );
			j.K( "oggetti" ).N( World.Items.Count );
			j.K( "account" ).N( Accounts.Count );
			j.K( "memoria_gestita_mb" ).D( GC.GetTotalMemory( false ) / 1048576.0 );
			j.K( "memoria_processo_mb" ).D( pr.WorkingSet64 / 1048576.0 );
			j.K( "thread" ).N( pr.Threads.Count );
			j.K( "cicli_al_secondo" ).D( SafeCps() );
			j.K( "equilibrio" ).N( AetherGlobe.BalanceLevel );
			j.K( "equilibrio_inclinazione" ).D( MyServerSettings.BalanceTilt() );
			j.K( "campione_bene" ).S( AetherGlobe.GoodChamp != null ? AetherGlobe.GoodChamp.Name : null );
			j.K( "campione_male" ).S( AetherGlobe.EvilChamp != null ? AetherGlobe.EvilChamp.Name : null );
			j.K( "ultimo_salvataggio" ).S( m_UltimoSalvataggio == DateTime.MinValue ? null : m_UltimoSalvataggio.ToString( "o" ) );
			j.K( "salvataggio_minuti" ).D( MyServerSettings.ServerSaveMinutes() );
			j.K( "salvando" ).B( World.Saving );
			j.K( "salvataggi_automatici" ).B( AutoSave.SavesEnabled );
			j.K( "pagine_aiuto" ).N( PageQueue.List.Count );
			PannelloSerate.Serata sr = PannelloSerate.Corrente;
			j.K( "serata" );
			if ( sr == null ) j.S( null );
			else
			{
				j.Ogg(); j.K( "fine" ).S( sr.Fine.ToString( "o" ) ); j.K( "minuti" ).D( sr.Minuti ); j.K( "oro" ).N( sr.Oro );
				j.K( "testo" ).S( sr.Testo ); j.K( "autore" ).S( sr.Autore ); j.K( "beneficiari" ).N( sr.Account.Count ); j.Fine();
			}
			j.Fine();
			return j.ToString();
		}

		private static double SafeCps()
		{
			try { return Core.AverageCPS; } catch { return 0; }
		}

		private static void DatiGiocatore( Json j, Mobile m, bool dettagli )
		{
			PlayerMobile pm = m as PlayerMobile;
			Account a = m.Account as Account;
			j.Ogg();
			j.K( "serial" ).N( m.Serial.Value );
			j.K( "nome" ).S( m.Name );
			j.K( "account" ).S( a != null ? a.Username : null );
			j.K( "livello" ).S( m.AccessLevel.ToString() );
			j.K( "online" ).B( m.NetState != null );
			j.K( "ip" ).S( m.NetState != null ? m.NetState.Address.ToString() : null );
			Map pm_; Point3D pp_; PannelloPrigione.Posizione( m, out pm_, out pp_ );     // anche per chi è disconnesso
			j.K( "mappa" ).N( pm_ != null ? pm_.MapID : -1 );
			j.K( "mappa_nome" ).S( pm_ != null ? pm_.Name : null );
			j.K( "x" ).N( pp_.X ); j.K( "y" ).N( pp_.Y ); j.K( "z" ).N( pp_.Z );
			j.K( "regione" ).S( m.Region != null ? m.Region.Name : null );
			j.K( "vivo" ).B( m.Alive );
			j.K( "pf" ).N( m.Hits ); j.K( "pf_max" ).N( m.HitsMax );
			j.K( "vigore" ).N( m.Stam ); j.K( "vigore_max" ).N( m.StamMax );
			j.K( "mana" ).N( m.Mana ); j.K( "mana_max" ).N( m.ManaMax );
			j.K( "forza" ).N( m.RawStr ); j.K( "destrezza" ).N( m.RawDex ); j.K( "intelligenza" ).N( m.RawInt );
			j.K( "abilita_totale" ).D( m.SkillsTotal / 10.0 );
			j.K( "fama" ).N( m.Fame ); j.K( "karma" ).N( m.Karma );
			j.K( "uccisioni" ).N( m.Kills );
			j.K( "criminale" ).B( m.Criminal );
			j.K( "congelato" ).B( m.Frozen );
			j.K( "femmina" ).B( m.Female );
			PannelloPrigione.Detenuto dp = PannelloPrigione.Trova( m );
			j.K( "in_prigione" ).B( dp != null );
			if ( dp != null ) j.K( "prigione_fine" ).S( dp.Fine == DateTime.MaxValue ? null : DateTime.SpecifyKind( dp.Fine, DateTimeKind.Utc ).ToString( "o" ) );
			if ( pm != null )
			{
				j.K( "ore_gioco" ).D( pm.GameTime.TotalHours );
				j.K( "principiante" ).B( BeginnerProtection.IsActive( pm ) );
				j.K( "principiante_stato" ).N( pm.BeginnerState );
				j.K( "punti_comprati" ).D( pm.PuntiComprati / 10.0 );
				j.K( "percorso_guidato" ).N( pm.PercorsoGuidato );

				j.K( "ispirazione_min" ).D( pm.InspirationMinutes );
				j.K( "avatar" ).B( pm.Avatar );
				j.K( "anima_legata" ).B( pm.SoulBound );
				j.K( "morti" ).N( pm.Deaths );
				j.K( "creato" ).S( pm.CreationTime.ToString( "o" ) );
			}
			if ( dettagli )
			{
				j.K( "titolo" ).S( m.Title );
				j.K( "oro_banca" ).N( SafeBalance( m ) );
				j.K( "seguaci" ).N( m.Followers ); j.K( "seguaci_max" ).N( m.FollowersMax );
				j.K( "peso" ).N( m.TotalWeight );
				j.K( "abilita" ).Arr();
				for ( int i = 0; i < m.Skills.Length; i++ )
				{
					Skill s = m.Skills[i];
					if ( s == null ) continue;
					j.Ogg();
					j.K( "nome" ).S( s.Name );
					j.K( "valore" ).D( s.Base );
					j.K( "tetto" ).D( s.Cap );
					j.K( "blocco" ).S( s.Lock.ToString() );
					j.Fine();
				}
				j.FineArr();
				j.K( "equipaggiamento" ).Arr();
				foreach ( Item it in m.Items )
				{
					if ( it == m.Backpack || it is BankBox ) continue;
					j.Ogg(); j.K( "nome" ).S( NomeOggetto( it ) ); j.K( "strato" ).S( it.Layer.ToString() ); j.Fine();
				}
				j.FineArr();
				j.K( "zaino_oggetti" ).N( m.Backpack != null ? m.Backpack.TotalItems : 0 );
				j.K( "zaino_oro" ).N( m.Backpack != null ? m.Backpack.GetAmount( typeof( Gold ) ) : 0 );
			}
			j.Fine();
		}

		private static int SafeBalance( Mobile m )
		{
			try { return Banker.GetBalance( m ); } catch { return 0; }
		}

		private static string NomeOggetto( Item it )
		{
			if ( !String.IsNullOrEmpty( it.Name ) ) return it.Name;
			return it.GetType().Name;
		}

		private static string Giocatori()
		{
			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true ); j.K( "giocatori" ).Arr();
			foreach ( NetState ns in NetState.Instances )
				if ( ns.Mobile != null )
					DatiGiocatore( j, ns.Mobile, false );
			j.FineArr(); j.Fine();
			return j.ToString();
		}

		private static Mobile TrovaMobile( NameValueCollection p )
		{
			int serial;
			if ( !int.TryParse( p["serial"], out serial ) )
				throw new RichiestaErrata( "serial mancante" );
			Mobile m = World.FindMobile( (Serial)serial );
			if ( m == null || !( m is PlayerMobile ) )
				throw new RichiestaErrata( "personaggio non trovato" );
			return m;
		}

		private static string Personaggio( NameValueCollection p )
		{
			Mobile m = TrovaMobile( p );
			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true ); j.K( "personaggio" ); DatiGiocatore( j, m, true ); j.Fine();
			return j.ToString();
		}

		private static string ElencoAccount()
		{
			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true ); j.K( "account" ).Arr();
			foreach ( IAccount ia in Accounts.GetAccounts() )
			{
				Account a = ia as Account;
				if ( a == null ) continue;
				j.Ogg();
				j.K( "nome" ).S( a.Username );
				j.K( "livello" ).S( a.AccessLevel.ToString() );
				j.K( "bloccato" ).B( a.Banned );
				j.K( "creato" ).S( a.Created.ToString( "o" ) );
				j.K( "ultimo_accesso" ).S( a.LastLogin.ToString( "o" ) );
				j.K( "ore_totali" ).D( a.TotalGameTime.TotalHours );
				j.K( "ip" ).S( a.LoginIPs.Length > 0 ? a.LoginIPs[0].ToString() : null );
				j.K( "personaggi" ).Arr();
				for ( int i = 0; i < a.Length; i++ )
				{
					Mobile m = a[i];
					if ( m == null ) continue;
					PlayerMobile pm = m as PlayerMobile;
					j.Ogg();
					j.K( "serial" ).N( m.Serial.Value );
					j.K( "nome" ).S( m.Name );
					j.K( "online" ).B( m.NetState != null );
					j.K( "ore_gioco" ).D( pm != null ? pm.GameTime.TotalHours : 0 );
					j.K( "abilita_totale" ).D( m.SkillsTotal / 10.0 );
					Map cm_; Point3D cp_; PannelloPrigione.Posizione( m, out cm_, out cp_ );
					j.K( "mappa" ).N( cm_ != null ? cm_.MapID : -1 );
					j.K( "x" ).N( cp_.X ); j.K( "y" ).N( cp_.Y );
					j.Fine();
				}
				j.FineArr();
				j.Fine();
			}
			j.FineArr(); j.Fine();
			return j.ToString();
		}

		private static string Mondo()
		{
			Dictionary<int, int[]> perMappa = new Dictionary<int, int[]>(); // giocatori, creature, png, oggetti
			Dictionary<string, int> creature = new Dictionary<string, int>();
			int animali = 0, venditori = 0;
			foreach ( Mobile m in World.Mobiles.Values )
			{
				if ( m.Map == null || m.Map == Map.Internal ) continue;
				int id = m.Map.MapID;
				int[] c;
				if ( !perMappa.TryGetValue( id, out c ) ) perMappa[id] = c = new int[4];
				if ( m.Player ) c[0]++;
				else if ( m is BaseVendor ) { c[2]++; venditori++; }
				else if ( m is BaseCreature )
				{
					BaseCreature bc = (BaseCreature)m;
					if ( bc.Controlled ) animali++;
					else
					{
						c[1]++;
						string t = m.GetType().Name;
						int n; creature.TryGetValue( t, out n ); creature[t] = n + 1;
					}
				}
			}
			int case_ = 0, barche = 0;
			foreach ( Item it in World.Items.Values )
			{
				if ( it.Map == null || it.Map == Map.Internal || it.Parent != null ) continue;
				int[] c;
				if ( !perMappa.TryGetValue( it.Map.MapID, out c ) ) perMappa[it.Map.MapID] = c = new int[4];
				c[3]++;
				if ( it is BaseHouse ) case_++;
				else if ( it is BaseBoat ) barche++;
			}

			List<KeyValuePair<string, int>> top = new List<KeyValuePair<string, int>>( creature );
			top.Sort( delegate( KeyValuePair<string, int> a, KeyValuePair<string, int> b ) { return b.Value.CompareTo( a.Value ); } );

			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true );
			j.K( "mappe" ).Arr();
			foreach ( KeyValuePair<int, int[]> kv in perMappa )
			{
				Map mp = Map.Maps[kv.Key];
				j.Ogg(); j.K( "id" ).N( kv.Key ); j.K( "nome" ).S( mp != null ? mp.Name : "?" );
				j.K( "giocatori" ).N( kv.Value[0] ); j.K( "creature" ).N( kv.Value[1] ); j.K( "png" ).N( kv.Value[2] ); j.K( "oggetti" ).N( kv.Value[3] );
				j.Fine();
			}
			j.FineArr();
			j.K( "creature_piu_numerose" ).Arr();
			for ( int i = 0; i < top.Count && i < 25; i++ ) { j.Ogg(); j.K( "tipo" ).S( top[i].Key ); j.K( "numero" ).N( top[i].Value ); j.Fine(); }
			j.FineArr();
			j.K( "animali_domestici" ).N( animali ); j.K( "venditori" ).N( venditori );
			j.K( "case" ).N( case_ ); j.K( "barche" ).N( barche );
			j.K( "gilde" ).N( BaseGuild.List.Count );
			j.K( "equilibrio" ).N( AetherGlobe.BalanceLevel );
			j.Fine();
			return j.ToString();
		}

		private static string Luoghi()
		{
			Json j = new Json();
			HashSet<string> visti = new HashSet<string>();
			j.Ogg(); j.K( "ok" ).B( true ); j.K( "luoghi" ).Arr();
			foreach ( Region r in Region.Regions )
			{
				if ( r.Map == null || r.Map == Map.Internal || String.IsNullOrEmpty( r.Name ) || r.GoLocation == Point3D.Zero ) continue;
				string chiave = r.Map.MapID + "|" + r.Name;
				if ( !visti.Add( chiave ) ) continue;
				j.Ogg();
				j.K( "nome" ).S( r.Name ); j.K( "mappa" ).N( r.Map.MapID );
				j.K( "x" ).N( r.GoLocation.X ); j.K( "y" ).N( r.GoLocation.Y ); j.K( "z" ).N( r.GoLocation.Z );
				j.K( "tipo" ).S( r.GetType().Name );
				j.Fine();
			}
			j.FineArr(); j.Fine();
			return j.ToString();
		}

		private static string OggettiMappa( NameValueCollection p )
		{
			int mappa;
			int.TryParse( p["mappa"], out mappa );
			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true ); j.K( "oggetti" ).Arr();
			foreach ( Item it in World.Items.Values )
			{
				if ( it.Map == null || it.Map.MapID != mappa || it.Parent != null ) continue;
				string tipo = it is BaseHouse ? "casa" : it is BaseBoat ? "barca" : null;
				if ( tipo == null ) continue;
				Mobile owner = it is BaseHouse ? ( (BaseHouse)it ).Owner : ( (BaseBoat)it ).Owner;
				j.Ogg(); j.K( "tipo" ).S( tipo ); j.K( "x" ).N( it.X ); j.K( "y" ).N( it.Y );
				j.K( "proprietario" ).S( owner != null ? owner.Name : null ); j.Fine();
			}
			j.FineArr(); j.Fine();
			return j.ToString();
		}

		private static string Pagine()
		{
			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true ); j.K( "pagine" ).Arr();
			ArrayList list = PageQueue.List;
			for ( int i = 0; i < list.Count; i++ )
			{
				PageEntry e = list[i] as PageEntry;
				if ( e == null ) continue;
				j.Ogg();
				j.K( "indice" ).N( i );
				j.K( "mittente" ).S( e.Sender != null ? e.Sender.Name : null );
				j.K( "serial" ).N( e.Sender != null ? e.Sender.Serial.Value : 0 );
				j.K( "tipo" ).S( PageQueue.GetPageTypeName( e.Type ) );
				j.K( "messaggio" ).S( e.Message );
				j.K( "inviata" ).S( e.Sent.ToString( "o" ) );
				j.K( "gestita_da" ).S( e.Handler != null ? e.Handler.Name : null );
				j.Fine();
			}
			j.FineArr(); j.Fine();
			return j.ToString();
		}

		private static string Prigione()
		{
			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true );
			j.K( "mappa" ).N( PannelloPrigione.Mappa.MapID ); j.K( "x" ).N( PannelloPrigione.Cella.X ); j.K( "y" ).N( PannelloPrigione.Cella.Y );
			j.K( "detenuti" ).Arr();
			foreach ( PannelloPrigione.Detenuto d in PannelloPrigione.Elenco )
			{
				Mobile m = World.FindMobile( d.Serial );
				Account a = Accounts.GetAccount( d.Account ) as Account;
				bool online = false;
				if ( a != null ) for ( int i = 0; i < a.Length; i++ ) if ( a[i] != null && a[i].NetState != null ) online = true;
				j.Ogg();
				j.K( "serial" ).N( d.Serial.Value );
				j.K( "nome" ).S( m != null ? m.Name : "?" );
				j.K( "account" ).S( d.Account );
				j.K( "online" ).B( online );
				j.K( "inizio" ).S( DateTime.SpecifyKind( d.Inizio, DateTimeKind.Utc ).ToString( "o" ) );
				j.K( "fine" ).S( d.SenzaScadenza ? null : DateTime.SpecifyKind( d.Fine, DateTimeKind.Utc ).ToString( "o" ) );
				j.K( "residuo_min" ).D( d.SenzaScadenza ? -1 : d.Residuo.TotalMinutes );
				j.K( "motivo" ).S( d.Motivo ); j.K( "autore" ).S( d.Autore );
				j.K( "personaggi" ).N( d.Origini.Count );
				j.K( "origine" ).S( String.Format( "{0} {1},{2}", d.MappaOrigine != null ? d.MappaOrigine.Name : "?", d.Origine_.X, d.Origine_.Y ) );
				j.Fine();
			}
			j.FineArr(); j.Fine();
			return j.ToString();
		}

		/// <summary>Contenuto dello zaino o della cassetta in banca di un personaggio, con i contenitori annidati
		/// (al massimo 600 oggetti). Sola lettura.</summary>
		private static string Contenuto( NameValueCollection p )
		{
			Mobile m = TrovaMobile( p );
			string dove = p["dove"] ?? "zaino";
			Container c = dove == "banca" ? (Container)m.BankBox : m.Backpack;
			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true ); j.K( "nome" ).S( m.Name ); j.K( "dove" ).S( dove );
			int[] conta = new int[] { 0 };
			j.K( "oggetti" ).Arr();
			if ( c != null ) Elenca( j, c, 0, conta );
			j.FineArr();
			j.K( "troncato" ).B( conta[0] >= 600 );
			j.K( "oro_banca" ).N( SafeBalance( m ) );
			j.Fine();
			return j.ToString();
		}

		private static void Elenca( Json j, Container c, int livello, int[] conta )
		{
			foreach ( Item it in c.Items )
			{
				if ( conta[0] >= 600 ) return;
				conta[0]++;
				j.Ogg();
				j.K( "serial" ).N( it.Serial.Value );
				j.K( "nome" ).S( NomeLeggibile( it ) );
				j.K( "tipo" ).S( it.GetType().Name );
				j.K( "quantita" ).N( it.Amount );
				j.K( "livello" ).N( livello );
				j.K( "contenitore" ).B( it is Container );
				if ( it is Container ) j.K( "dentro" ).N( ( (Container)it ).TotalItems );
				if ( it is BankCheck ) j.K( "valore" ).N( ( (BankCheck)it ).Worth );
				j.Fine();
				if ( it is Container && livello < 6 )
					Elenca( j, (Container)it, livello + 1, conta );
			}
		}

		/// <summary>Il nome dell'oggetto: quello dato nel gioco, altrimenti il tipo con gli spazi ("BankCheck" → "Bank Check").</summary>
		private static string NomeLeggibile( Item it )
		{
			if ( !String.IsNullOrEmpty( it.Name ) )
			{
				try { return Localization.Translate( it.Name ) ?? it.Name; } catch { return it.Name; }
			}
			string t = it.GetType().Name;

			StringBuilder b = new StringBuilder( t.Length + 4 );
			for ( int i = 0; i < t.Length; i++ )
			{
				if ( i > 0 && char.IsUpper( t[i] ) && !char.IsUpper( t[i - 1] ) ) b.Append( ' ' );
				b.Append( t[i] );
			}
			return b.ToString();
		}

		private static string Cronaca( NameValueCollection p )

		{
			int dopo;
			int.TryParse( p["dopo"] ?? "0", out dopo );
			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true ); j.K( "ultimo" ).N( PannelloCronaca.Ultimo ); j.K( "eventi" ).Arr();
			foreach ( PannelloCronaca.Evento e in PannelloCronaca.Dopo( dopo ) )
			{
				j.Ogg(); j.K( "id" ).N( e.Id ); j.K( "quando" ).S( e.Quando.ToString( "o" ) );
				j.K( "categoria" ).S( e.Categoria ); j.K( "testo" ).S( e.Testo ); j.Fine();
			}
			j.FineArr(); j.Fine();
			return j.ToString();
		}

		private static string Impostazioni()

		{
			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true ); j.K( "valori" ).Ogg();
			foreach ( KeyValuePair<string, string> kv in PannelloConfig.Valori() )
				j.K( kv.Key ).S( kv.Value );
			j.Fine(); j.Fine();
			return j.ToString();
		}

		// ------------------------------------------------------------------ arresto e salvataggi
		private static bool m_Arresto;

		/// <summary>Arresto chiesto dal pannello: salva il mondo ed esce, senza passare dalla console
		/// (che il comando "pages" poteva lasciare in attesa di un numero).</summary>
		private static string Arresta()
		{
			if ( !m_Arresto )
			{
				m_Arresto = true;
				AutoSave.SavesEnabled = false;
				Timer.DelayCall( TimeSpan.FromSeconds( 0.5 ), new TimerCallback( delegate
				{
					try { AutoSave.SaveDuringRestart(); }
					catch ( Exception e ) { Console.WriteLine( "Pannello: salvataggio prima dell'arresto non riuscito: {0}", e ); }
					PannelloSupervisione.Esci( false );
				} ) );
			}
			return Ok( "salvataggio del mondo e arresto in corso" );
		}

		private static int m_Sospensione;

		/// <summary>Sospende o riattiva i salvataggi automatici (per un backup coerente). La sospensione
		/// scade da sola dopo "minuti" (predefinito 10), anche se il pannello non la revoca.</summary>
		private static string SalvataggiAutomatici( NameValueCollection p )
		{
			bool attivi = p["attivi"] != "0";
			int n = ++m_Sospensione;
			if ( attivi )
				AutoSave.SavesEnabled = true;
			else
			{
				double minuti;
				if ( !double.TryParse( p["minuti"] ?? "10", NumberStyles.Float, CultureInfo.InvariantCulture, out minuti ) || minuti <= 0 || minuti > 60 ) minuti = 10;
				AutoSave.SavesEnabled = false;
				Timer.DelayCall( TimeSpan.FromMinutes( minuti ), new TimerCallback( delegate
				{
					if ( n == m_Sospensione && !m_Arresto && !AutoSave.SavesEnabled )
					{
						AutoSave.SavesEnabled = true;
						Console.WriteLine( "Pannello: la sospensione dei salvataggi automatici è scaduta, riattivati" );
					}
				} ) );
			}
			Json j = new Json();
			j.Ogg(); j.K( "ok" ).B( true ); j.K( "salvataggi_automatici" ).B( AutoSave.SavesEnabled ); j.K( "salvando" ).B( World.Saving );
			j.K( "ultimo_salvataggio" ).S( m_UltimoSalvataggio == DateTime.MinValue ? null : m_UltimoSalvataggio.ToString( "o" ) );
			j.Fine();
			return j.ToString();
		}

		// ------------------------------------------------------------------ azioni
		private static string Ok( string msg )
		{
			return "{\"ok\":true,\"messaggio\":" + Json.Str( msg ) + "}";
		}

		/// <summary>Livello dell'amministratore che agisce dal pannello (parametro "autore", messo dal backend).</summary>
		private static AccessLevel LivelloAutore( NameValueCollection p )
		{
			Account a = Accounts.GetAccount( p["autore"] ?? "" ) as Account;
			if ( a == null || a.Banned || a.AccessLevel < AccessLevel.Administrator )
				throw new RichiestaErrata( "permessi insufficienti" );
			return a.AccessLevel;
		}

		/// <summary>Si può agire su un account solo se ha un grado più basso del proprio (o se è il proprio, quando permesso).</summary>
		private static void ControllaGrado( NameValueCollection p, Account bersaglio, bool ancheSeStesso )
		{
			AccessLevel mio = LivelloAutore( p );
			bool stesso = Insensitive.Equals( bersaglio.Username, p["autore"] ?? "" );
			if ( stesso && ancheSeStesso ) return;
			if ( stesso ) throw new RichiestaErrata( "non puoi farlo sul tuo account" );
			if ( bersaglio.AccessLevel >= mio && mio < AccessLevel.Owner )
				throw new RichiestaErrata( "l'account " + bersaglio.Username + " ha un grado pari o superiore al tuo" );
			if ( bersaglio.AccessLevel > mio )
				throw new RichiestaErrata( "l'account " + bersaglio.Username + " ha un grado superiore al tuo" );
		}

		private static Account TrovaAccount( NameValueCollection p )
		{
			Account a = Accounts.GetAccount( p["account"] ?? "" ) as Account;
			if ( a == null ) throw new RichiestaErrata( "account non trovato" );
			return a;
		}

		private static string Azione( NameValueCollection p )
		{
			string tipo = p["tipo"] ?? "";
			string testo = ( p["testo"] ?? "" ).Trim();
			int colore = 0x35;
			int.TryParse( p["colore"], out colore );
			if ( colore <= 0 ) colore = 0x35;

			switch ( tipo )
			{
				case "annuncio":
				{
					if ( testo.Length == 0 ) throw new RichiestaErrata( "testo vuoto" );
					World.Broadcast( colore, false, "[Annuncio] " + testo );
					return Ok( "annuncio inviato a tutti" );
				}
				case "messaggio":
				{
					Mobile m = TrovaMobile( p );
					if ( testo.Length == 0 ) throw new RichiestaErrata( "testo vuoto" );
					m.SendMessage( colore, "[Amministratore] " + testo );
					m.SendGump( new Server.Gumps.NoticeGump( 1060637, 30720, "<BASEFONT COLOR=#FFFFFF>Messaggio dall'amministratore:<BR><BR>" + System.Web.HttpUtility.HtmlEncode( testo ) + "</BASEFONT>", 0xFFC000, 320, 180, null, null ) );
					return Ok( "messaggio inviato a " + m.Name );
				}
				case "espelli":
				{
					Mobile m = TrovaMobile( p );
					if ( m.NetState == null ) throw new RichiestaErrata( "il personaggio non è collegato" );
					if ( testo.Length > 0 ) m.SendMessage( 0x22, "Sei stato espulso: " + testo );
					NetState ns = m.NetState;
					Timer.DelayCall( TimeSpan.FromSeconds( 1.0 ), new TimerCallback( delegate { ns.Dispose(); } ) );
					return Ok( m.Name + " espulso" );
				}
				case "blocca":
				case "sblocca":
				{
					Account a = TrovaAccount( p );
					if ( a.AccessLevel >= AccessLevel.Administrator && tipo == "blocca" ) throw new RichiestaErrata( "non si può bloccare un amministratore" );
					ControllaGrado( p, a, false );
					a.Banned = tipo == "blocca";
					if ( a.Banned )
						for ( int i = 0; i < a.Length; i++ )
							if ( a[i] != null && a[i].NetState != null ) { NetState ns = a[i].NetState; Timer.DelayCall( TimeSpan.FromSeconds( 1.0 ), new TimerCallback( delegate { ns.Dispose(); } ) ); }
					return Ok( "account " + a.Username + ( a.Banned ? " bloccato" : " sbloccato" ) );
				}
				case "congela":
				case "scongela":
				{
					Mobile m = TrovaMobile( p );
					m.Frozen = tipo == "congela";
					m.SendMessage( 0x35, m.Frozen ? "Un potere superiore ti immobilizza." : "Puoi di nuovo muoverti." );
					return Ok( m.Name + ( m.Frozen ? " congelato" : " scongelato" ) );
				}
				case "resuscita":
				{
					Mobile m = TrovaMobile( p );
					if ( m.Alive ) throw new RichiestaErrata( "il personaggio è già vivo" );
					m.Resurrect();
					m.Hits = m.HitsMax;
					return Ok( m.Name + " resuscitato" );
				}
				case "cura":
				{
					Mobile m = TrovaMobile( p );
					if ( !m.Alive ) throw new RichiestaErrata( "il personaggio è morto: resuscitalo prima" );
					m.Hits = m.HitsMax; m.Stam = m.StamMax; m.Mana = m.ManaMax; m.CurePoison( m );
					m.FixedParticles( 0x376A, 9, 32, 5005, EffectLayer.Waist ); m.PlaySound( 0x1F2 );
					return Ok( m.Name + " curato" );
				}
				case "teletrasporta":
				{
					Mobile m = TrovaMobile( p );
					int mid, x, y, z;
					if ( !int.TryParse( p["mappa"], out mid ) || !int.TryParse( p["x"], out x ) || !int.TryParse( p["y"], out y ) )
						throw new RichiestaErrata( "coordinate mancanti" );
					Map map = mid >= 0 && mid < Map.Maps.Length ? Map.Maps[mid] : null;
					if ( map == null || map == Map.Internal ) throw new RichiestaErrata( "mappa non valida" );
					if ( x < 0 || y < 0 || x >= map.Width || y >= map.Height ) throw new RichiestaErrata( "coordinate fuori dalla mappa" );
					if ( PannelloPrigione.InPrigione( m ) ) throw new RichiestaErrata( m.Name + " è in prigione: liberalo prima di spostarlo" );
					if ( !int.TryParse( p["z"], out z ) ) z = PannelloPrigione.TrovaZ( map, x, y );

					Point3D dest = new Point3D( x, y, z );
					bool online = m.NetState != null;
					PannelloPrigione.Sposta( m, dest, map, true );
					if ( online ) m.SendMessage( 0x35, "Sei stato trasportato altrove da un potere superiore." );
					return Ok( String.Format( "{0} trasportato a {1} {2},{3},{4}{5}", m.Name, map.Name, x, y, z, online ? "" : " (ricomparirà lì al prossimo accesso)" ) );
				}
				case "livello":
				{
					Account a = TrovaAccount( p );
					AccessLevel lv;
					string nomeLv = ( p["livello"] ?? "" ).Trim();
					if ( nomeLv.Length == 0 || char.IsDigit( nomeLv[0] ) || nomeLv[0] == '-' ) throw new RichiestaErrata( "livello non valido" );
					try { lv = (AccessLevel)Enum.Parse( typeof( AccessLevel ), nomeLv, true ); }
					catch { throw new RichiestaErrata( "livello non valido" ); }
					if ( !Enum.IsDefined( typeof( AccessLevel ), lv ) ) throw new RichiestaErrata( "livello non valido" );
					ControllaGrado( p, a, false );
					if ( lv > LivelloAutore( p ) ) throw new RichiestaErrata( "non puoi assegnare un grado superiore al tuo" );
					a.AccessLevel = lv;
					for ( int i = 0; i < a.Length; i++ ) if ( a[i] != null ) a[i].AccessLevel = lv;
					return Ok( "account " + a.Username + " ora è " + lv );
				}
				case "password":
				{
					Account a = TrovaAccount( p );
					ControllaGrado( p, a, true );
					string pw = p["nuova"] ?? "";
					if ( pw.Length < 6 ) throw new RichiestaErrata( "la password deve avere almeno 6 caratteri" );
					a.SetPassword( pw );
					return Ok( "password dell'account " + a.Username + " cambiata" );
				}
				case "elimina-account":
				{
					Account a = TrovaAccount( p );
					if ( a.AccessLevel >= AccessLevel.Administrator ) throw new RichiestaErrata( "non si può eliminare un amministratore dal pannello" );
					ControllaGrado( p, a, false );
					for ( int i = 0; i < a.Length; i++ ) if ( a[i] != null && a[i].NetState != null ) a[i].NetState.Dispose();
					string nome = a.Username;
					a.Delete();
					return Ok( "account " + nome + " eliminato con i suoi personaggi" );
				}
				case "principiante":
				{
					Mobile m = TrovaMobile( p );
					PlayerMobile pm = (PlayerMobile)m;
					pm.BeginnerState = BeginnerProtection.StateActive;
					return Ok( "protezione del principiante riattivata per " + m.Name + " (vale finché non supera le soglie)" );
				}
				case "ispirazione":
				{
					Mobile m = TrovaMobile( p );
					double minuti;
					if ( !double.TryParse( p["minuti"], NumberStyles.Float, CultureInfo.InvariantCulture, out minuti ) ) throw new RichiestaErrata( "minuti non validi" );
					( (PlayerMobile)m ).InspirationMinutes = minuti;
					if ( minuti > 0 ) m.SendMessage( 0x59, "Ti senti ispirato: imparerai più in fretta per {0} minuti.", (int)minuti );
					return Ok( String.Format( "{0} minuti di ispirazione a {1}", (int)minuti, m.Name ) );
				}
				case "oro":
				{
					Mobile m = TrovaMobile( p );
					int q;
					if ( !int.TryParse( p["quantita"], out q ) || q <= 0 || q > 1000000 ) throw new RichiestaErrata( "quantità non valida (1-1.000.000)" );
					BankBox box = m.BankBox;
					if ( box == null ) throw new RichiestaErrata( "cassetta di sicurezza non disponibile" );
					box.DropItem( new BankCheck( q ) );
					m.SendMessage( 0x35, "Un assegno di {0} monete d'oro è stato depositato nella tua banca.", q );
					return Ok( String.Format( "assegno di {0} monete depositato nella banca di {1}", q, m.Name ) );
				}
				case "prigione":
				{
					Mobile m = TrovaMobile( p );
					double minuti;
					if ( !double.TryParse( p["minuti"] ?? "0", NumberStyles.Float, CultureInfo.InvariantCulture, out minuti ) || minuti < 0 ) throw new RichiestaErrata( "durata non valida" );
					string esito;
					try { esito = PannelloPrigione.Metti( m, minuti, testo, p["autore"] ); }
					catch ( InvalidOperationException e ) { throw new RichiestaErrata( e.Message ); }
					return Ok( String.Format( "{0}: {1} ({2})", m.Name, esito, minuti > 0 ? PannelloPrigione.Durata( TimeSpan.FromMinutes( minuti ) ) : "senza scadenza" ) );
				}
				case "libera":
				{
					Mobile m = TrovaMobile( p );
					if ( !PannelloPrigione.Libera( m, false ) ) throw new RichiestaErrata( m.Name + " non è in prigione" );
					return Ok( m.Name + " liberato e riportato dov'era" );
				}
				case "serata":
				{
					double ore, minuti; int oro;
					if ( !double.TryParse( p["ore"], NumberStyles.Float, CultureInfo.InvariantCulture, out ore ) ) throw new RichiestaErrata( "durata mancante" );
					if ( !double.TryParse( p["minuti"] ?? "0", NumberStyles.Float, CultureInfo.InvariantCulture, out minuti ) ) minuti = 0;
					if ( !int.TryParse( p["oro"] ?? "0", out oro ) ) oro = 0;
					try { PannelloSerate.Avvia( ore, minuti, oro, testo, p["autore"] ); }
					catch ( ArgumentException e ) { throw new RichiestaErrata( e.Message ); }
					return Ok( String.Format( "serata avviata per {0} ore: {1} giocatori in gioco hanno già ricevuto il premio", ore, PannelloSerate.Corrente.Account.Count ) );
				}
				case "fine-serata":
				{
					if ( !PannelloSerate.Termina() ) throw new RichiestaErrata( "nessuna serata in corso" );
					return Ok( "serata terminata" );
				}
				case "salva":
				{

					World.WaitForWriteCompletion();
					World.Save( true, false );     // scrittura completa prima di rispondere (serve al backup coerente)
					World.WaitForWriteCompletion();
					return Ok( "mondo salvato" );
				}
				case "rispondi-pagina":
				{
					// la richiesta si identifica per mittente (serial) e ora d'invio, non per posizione
					// nell'elenco: l'elenco cambia mentre l'amministratore scrive la risposta
					int serial;
					if ( !int.TryParse( p["serial"], out serial ) ) throw new RichiestaErrata( "richiesta di aiuto non indicata" );
					string inviata = p["inviata"] ?? "";
					PageEntry e = null;
					foreach ( object o in PageQueue.List )
					{
						PageEntry pe = o as PageEntry;
						if ( pe != null && pe.Sender != null && pe.Sender.Serial.Value == serial && pe.Sent.ToString( "o" ) == inviata ) { e = pe; break; }
					}
					if ( e == null ) throw new RichiestaErrata( "richiesta di aiuto non trovata: forse è già stata chiusa" );

					if ( e.Sender != null && testo.Length > 0 )
					{
						e.Sender.SendMessage( 0x35, "[Risposta dello staff] " + testo );
						e.Sender.SendGump( new Server.Gumps.NoticeGump( 1060637, 30720, "<BASEFONT COLOR=#FFFFFF>Risposta alla tua richiesta di aiuto:<BR><BR>" + System.Web.HttpUtility.HtmlEncode( testo ) + "</BASEFONT>", 0xFFC000, 320, 200, null, null ) );
					}
					PageQueue.Remove( e );
					return Ok( "richiesta di aiuto chiusa" );
				}
				default:
					throw new RichiestaErrata( "azione sconosciuta: " + tipo );
			}
		}
	}

	/// <summary>Scrittore JSON minimale (nessuna dipendenza esterna).</summary>
	public class Json
	{
		private readonly StringBuilder m_Sb = new StringBuilder();
		private readonly Stack<bool> m_Primo = new Stack<bool>();
		private bool m_DopoChiave;

		public static string Str( string s )
		{
			if ( s == null ) return "null";
			StringBuilder b = new StringBuilder( s.Length + 2 );
			b.Append( '"' );
			foreach ( char c in s )
			{
				switch ( c )
				{
					case '"': b.Append( "\\\"" ); break;
					case '\\': b.Append( "\\\\" ); break;
					case '\n': b.Append( "\\n" ); break;
					case '\r': b.Append( "\\r" ); break;
					case '\t': b.Append( "\\t" ); break;
					default:
						if ( c < 0x20 ) b.AppendFormat( "\\u{0:x4}", (int)c );
						else b.Append( c );
						break;
				}
			}
			b.Append( '"' );
			return b.ToString();
		}

		private void Valore()
		{
			if ( m_DopoChiave ) { m_DopoChiave = false; return; }
			if ( m_Primo.Count > 0 )
			{
				if ( !m_Primo.Peek() ) m_Sb.Append( ',' );
				m_Primo.Pop(); m_Primo.Push( false );
			}
		}

		public Json Ogg() { Valore(); m_Sb.Append( '{' ); m_Primo.Push( true ); return this; }
		public Json Fine() { m_Sb.Append( '}' ); m_Primo.Pop(); return this; }
		public Json Arr() { Valore(); m_Sb.Append( '[' ); m_Primo.Push( true ); return this; }
		public Json FineArr() { m_Sb.Append( ']' ); m_Primo.Pop(); return this; }
		public Json K( string k ) { Valore(); m_Sb.Append( Str( k ) ).Append( ':' ); m_DopoChiave = true; return this; }
		public Json S( string s ) { Valore(); m_Sb.Append( Str( s ) ); return this; }
		public Json N( long n ) { Valore(); m_Sb.Append( n.ToString( CultureInfo.InvariantCulture ) ); return this; }
		public Json D( double d ) { Valore(); m_Sb.Append( double.IsNaN( d ) || double.IsInfinity( d ) ? "0" : Math.Round( d, 2 ).ToString( CultureInfo.InvariantCulture ) ); return this; }
		public Json B( bool b ) { Valore(); m_Sb.Append( b ? "true" : "false" ); return this; }
		public override string ToString() { return m_Sb.ToString(); }
	}
}
