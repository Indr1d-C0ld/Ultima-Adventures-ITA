using System;
using Server;

namespace Server.Misc
{
	/// <summary>
	/// Uscita del server di gioco quando è sorvegliato dal pannello di amministrazione.
	/// Il pannello avvia il gioco con la variabile d'ambiente UA_PANNELLO=1. In quel caso un riavvio chiesto
	/// dall'interno del gioco (menu admin, [restart, console, ...) NON deve lanciare da sé una seconda copia
	/// (Core.Kill(true) farebbe Process.Start fuori dal controllo del pannello): il gioco scrive in console
	/// una riga di servizio letta dal pannello, poi esce; è il pannello a riavviarlo (o a lasciarlo spento).
	/// </summary>
	public static class PannelloSupervisione
	{
		public const string Prefisso = "[pannello-uscita] ";

		public static bool Attiva
		{
			get { return Environment.GetEnvironmentVariable( "UA_PANNELLO" ) == "1"; }
		}

		/// <summary>Sostituisce Core.Kill(riavvia) in tutti gli script.</summary>
		public static void Esci( bool riavvia )
		{
			if ( !Attiva )
			{
				Core.Kill( riavvia );
				return;
			}

			Annuncia( riavvia );
			Core.Kill( false );
		}

		/// <summary>Scrive la riga di servizio per il pannello (arresto voluto o riavvio richiesto).</summary>
		public static void Annuncia( bool riavvia )
		{
			if ( !Attiva )
				return;
			try
			{
				Console.WriteLine( Prefisso + ( riavvia ? "riavvio" : "arresto" ) );
				Console.Out.Flush();
			}
			catch { }
		}
	}
}
