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
			return Trova( chiave, out v ) && int.TryParse( v, NumberStyles.Integer, CultureInfo.InvariantCulture, out r ) ? r : predefinito;
		}

		public static double Double( string chiave, double predefinito )
		{
			string v; double r;
			return Trova( chiave, out v ) && double.TryParse( v.Replace( ',', '.' ), NumberStyles.Float, CultureInfo.InvariantCulture, out r ) ? r : predefinito;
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
