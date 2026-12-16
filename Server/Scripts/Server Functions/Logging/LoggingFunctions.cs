using System;
using Server;
using System.Collections;
using System.Collections.Generic;
using Server.Misc;
using Server.Items;
using Server.Network;
using Server.Commands;
using Server.Commands.Generic;
using Server.Mobiles;
using Server.Accounting;
using Server.Regions;
using System.IO;

namespace Server.Misc
{
    class LoggingFunctions
    {
		public static bool LoggingEvents()
		{
			return true; // SET TO TRUE TO ENABLE LOG SYSTEM FOR GAME EVENTS AND TOWN CRIERS
		}

		public static void CreateFile(string sPath)
		{
			/// CREATE THE FILE IF IT DOES NOT EXIST ///
			StreamWriter w = null; 
			try
			{
				using (w = File.AppendText( sPath ) ){}
			}
			catch(Exception)
			{
			}
			finally
			{
				if (w != null)
					w.Dispose();
			}
		}

		public static void UpdateFile(string filename, string header)
		{
			int nLine = 0;
			int nTrim = 250;
			string tempfile = Path.GetTempFileName();
			StreamWriter writer = null;
			StreamReader reader = null;
			using (writer = new StreamWriter(tempfile))
			using (reader = new StreamReader(filename))
			{
				writer.WriteLine(header);
				while (!reader.EndOfStream)
				{
					nLine = nLine + 1;
					if ( nLine < nTrim )
					{
						writer.WriteLine(reader.ReadLine());
					}
					else
					{
						reader.ReadLine();
					}
				}
			}

			if (writer != null)
				writer.Dispose();

			if (reader != null)
				reader.Dispose();

			File.Copy(tempfile, filename, true);
			File.Delete(tempfile);
		}

		public static void DeleteFile(string filename)
		{
			try
			{
				File.Delete(filename);
			}
			catch(Exception)
			{
			}
		}

		public static string LogEvent( string sEvent, string sLog )
		{
			if ( LoggingFunctions.LoggingEvents() == true )
			{
				DiscordBridge.ReportGameEvent( sEvent, sLog );

				if ( sLog != "Logging Server" )
				{
					LoggingFunctions.LogServer( "Start - " + sLog );
				}
				
				if ( !Directory.Exists( "Info" ) )
					Directory.CreateDirectory( "Info" );

				string sPath = "Info/adventures.txt";

				if ( sLog == "Logging Adventures" ){ sPath = "Info/adventures.txt"; }
				else if ( sLog == "Logging Quests" ){ sPath = "Info/quests.txt"; }
				else if ( sLog == "Logging Battles" ){ sPath = "Info/battles.txt"; }
				else if ( sLog == "Logging Deaths" ){ sPath = "Info/deaths.txt"; }
				else if ( sLog == "Logging Murderers" ){ sPath = "Info/murderers.txt"; }
				else if ( sLog == "Logging Journies" ){ sPath = "Info/journies.txt"; }
				else if ( sLog == "Logging Server" ){ sPath = "Info/server.txt"; }
				else if ( sLog == "Logging Misc" ){ sPath = "Info/misc.txt"; } // FINAL
				else if ( sLog == "Logging Bodies" ){ sPath = "Info/player-corpses.txt"; }
				
				
				CreateFile( sPath );

				/// PREPEND THE FILE WITH THE EVENT ///
				try
				{
					UpdateFile(sPath, sEvent);
				}
				catch(Exception)
				{
				}
				
				if ( sLog != "Logging Server" )
				{
					LoggingFunctions.LogServer( "Done - " + sLog );
				}
			}
			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogRead( string sLog, Mobile m )
		{
			if ( !Directory.Exists( "Info" ) )
				Directory.CreateDirectory( "Info" );

			string sPath = "Info/adventures.txt";

			if ( sLog == "Logging Adventures" ){ sPath = "Info/adventures.txt"; }
			else if ( sLog == "Logging Quests" ){ sPath = "Info/quests.txt"; }
			else if ( sLog == "Logging Battles" ){ sPath = "Info/battles.txt"; }
			else if ( sLog == "Logging Deaths" ){ sPath = "Info/deaths.txt"; }
			else if ( sLog == "Logging Murderers" ){ sPath = "Info/murderers.txt"; }
			else if ( sLog == "Logging Journies" ){ sPath = "Info/journies.txt"; }
			else if ( sLog == "Logging Misc" ){ sPath = "Info/misc.txt"; } // FINAL

			string sBreak = "";

			if ( sLog == "Logging Murderers"){ sBreak = "<br>"; }
			string sLogEntries = "<basefont color=#FFC000><big>";

			CreateFile( sPath );

			string eachLine = "";
			int nLine = 0;
			int nBlank = 1;
			StreamReader reader = null;

			try
			{
				using (reader = new StreamReader( sPath ))
				{
					while (!reader.EndOfStream)
					{
						eachLine = reader.ReadLine();
						string[] eachWord = eachLine.Split('#');
						nLine = 1;
						foreach (string eachWords in eachWord)
						{
							if ( nLine == 1 ){ nLine = 2; sLogEntries = sLogEntries + eachWords + ".<br>" + sBreak; nBlank = 0; }
							else { nLine = 1; sLogEntries = sLogEntries + " - " + eachWords + "<br><br>"; }
						}
					}
				}
			}
			catch(Exception)
			{
					sLogEntries = sLogEntries + "Mi dispiace, " + m.Name + ", ora sono occupato.";
			}
			finally
			{
				if (reader != null)
					reader.Dispose();
			}

			if ( nBlank == 1 )
			{
				if ( sLog == "Logging Murderers" ){ sLogEntries = sLogEntries + "Sono lieto di dirti, " + m.Name + ", che nessuno è ricercato per omicidio."; }
				else if ( sLog == "Logging Battles" ){ sLogEntries = sLogEntries + "Mi dispiace, " + m.Name + ", non ho nuove storie di coraggio da raccontare."; }
				else if ( sLog == "Logging Adventures" ){ sLogEntries = sLogEntries + "Mi dispiace, " + m.Name + ", non ho nuovi pettegolezzi da raccontare."; }
				else if ( sLog == "Logging Quests" ){ sLogEntries = sLogEntries + "Mi dispiace, " + m.Name + ", non ho nuove imprese da raccontare."; }
				else if ( sLog == "Logging Deaths" ){ sLogEntries = sLogEntries + "Sono lieto di dirti, " + m.Name + ", che tutti gli abitanti di Sosaria sono vivi e in salute."; }
				else if ( sLog == "Logging Journies" ){ sLogEntries = sLogEntries + "Mi dispiace, " + m.Name + ", non ho nuove storie di esplorazioni da raccontare."; }
				else if ( sLog == "Logging Misc" ){ sLogEntries = sLogEntries + "Mi dispiace, " + m.Name + ", non ho niente per te, testa di rapa."; }
				else { sLogEntries = sLogEntries + "Mi dispiace, " + m.Name + ", non ho novità su queste cose."; }
			}

			sLogEntries = sLogEntries + "</big></basefont>";
			if ( sLogEntries.Contains(" .") ){ sLogEntries = sLogEntries.Replace(" .", "."); }
			if ( sLogEntries.Contains("..") ){ sLogEntries = sLogEntries.Replace("..", "."); }

			return sLogEntries;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogArticles( int article, int section )
		{
			if ( !Directory.Exists( "Info/Articles" ) )
				Directory.CreateDirectory( "Info/Articles" );

			if ( article > 10 ){ article = 0; }
			else if ( article > 0 ){}
			else { article = 0; }

			string text = article.ToString();

			string path = "Info/Articles/" + text + ".txt";

			string part = "";

			string title = "";
			string date = "";
			string message = "";

			CreateFile( path );

			StreamReader reader = null;

			int line = 0;

			try
			{
				using (reader = new StreamReader( path ))
				{
					while (!reader.EndOfStream)
					{
						if ( line == 0 ){ title = reader.ReadLine(); }
						else if ( line == 1 ){ date = reader.ReadLine(); }
						else { message = reader.ReadLine(); }

						line++;
					}
				}
			}
			catch(Exception)
			{
			}
			finally
			{
				if (reader != null)
					reader.Dispose();
			}

			if ( section == 1 ){ part = title; }
			else if ( section == 2 ){ part = date; }
			else if ( section == 3 ){ part = message; }


			if ( part.Contains(" .") ){ part = part.Replace(" .", "."); }

			return part;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static int TotalLines(string filePath)
		{
			int i = 0;
			using (StreamReader r = new StreamReader(filePath)){ while (r.ReadLine() != null) { i++; } }
			return i;
		}

		public static string LogShout()
		{
			LoggingFunctions.LogServer( "Start - Town Crier" );

			if ( !Directory.Exists( "Info" ) )
				Directory.CreateDirectory( "Info" );

			string sLog = "Logging Adventures";
			switch ( Utility.Random( 7 ))
			{
				case 0: sLog = "Logging Deaths"; break;
				case 1: sLog = "Logging Quests"; break;
				case 2: sLog = "Logging Battles"; break;
				case 3: sLog = "Logging Journies"; break;
				case 4: sLog = "Logging Murderers"; break;
				case 5: sLog = "Logging Adventures"; break;
				case 6: sLog = "Logging Misc"; break;
			};

			string sPath = "Info/adventures.txt";

			if ( sLog == "Logging Adventures" ){ sPath = "Info/adventures.txt"; }
			else if ( sLog == "Logging Quests" ){ sPath = "Info/quests.txt"; }
			else if ( sLog == "Logging Battles" ){ sPath = "Info/battles.txt"; }
			else if ( sLog == "Logging Deaths" ){ sPath = "Info/deaths.txt"; }
			else if ( sLog == "Logging Murderers" ){ sPath = "Info/murderers.txt"; }
			else if ( sLog == "Logging Journies" ){ sPath = "Info/journies.txt"; }
			else if ( sLog == "Logging Misc" ){ sPath = "Info/misc.txt"; } // FINAL

			CreateFile( sPath );

			int lineCount = 1;
			string sGreet = "Udite, udite!";
				switch ( Utility.Random( 4 ))
				{
					case 0: sGreet = "Udite, udite!"; break;
					case 1: sGreet = "Ascoltate tutti!"; break;
					case 2: sGreet = "Salute a voi, ascoltate le mie parole!"; break;
					case 3: sGreet = "Attenzione, prego!"; break;
				};

			string myShout = "";
			if ( sLog == "Logging Murderers" ){ myShout = "Giustizia è fatta: nessun assassino vaga per le terre"; }
			else
			{
				switch ( Utility.Random( 4 ))
				{
					case 0: myShout = "Nulla di interessante è accaduto nelle terre"; break;
					case 1: myShout = "Le cose sono state tranquille, ultimamente"; break;
					case 2: myShout = "Le voci in giro non portano notizie"; break;
					case 3: myShout = "Non ho ancora sentito parlare di fatti recenti"; break;
				};
			}

			try
			{
				lineCount = TotalLines( sPath );
			}
			catch(Exception)
			{
			}

			lineCount = Utility.RandomMinMax( 1, lineCount );
			string readLine = "";
			StreamReader reader = null;
			int nWhichLine = 0;
			int nLine = 1;
			try
			{
				using (reader = new StreamReader( sPath ))
				{
					string line;

					while ((line = reader.ReadLine()) != null)
					{
						nWhichLine = nWhichLine + 1;
						if ( nWhichLine == lineCount )
						{
							readLine = line;
							string[] shoutOut = readLine.Split('#');
							foreach (string shoutOuts in shoutOut)
							{
								if ( nLine == 1 ){ nLine = 2; readLine = shoutOuts; }
							}
						}
					}
					if ( readLine != "" ){ myShout = readLine; }
				}
			}
			catch(Exception)
			{
			}
			finally
			{
				if (reader != null)
					reader.Dispose();
			}

			string sVerb1 = "";
			string sVerb2 = "";
			switch ( Utility.Random( 4 ))
			{
				case 0: sVerb1 = "was seen in";				sVerb2 = "was seen leaving"; 			break;
				case 1: sVerb1 = "was spotted in";			sVerb2 = "was spotted leaving"; 		break;
				case 2: sVerb1 = "was known to be in";		sVerb2 = "was seen near"; 				break;
				case 3: sVerb1 = "was rumored to be in";	sVerb2 = "was spotted by"; 				break;
			};

			myShout = sGreet + " " + myShout + "!";
			if ( myShout.Contains(" !") ){ myShout = myShout.Replace(" !", "!"); }
			if ( myShout.Contains(" entered ") ){ myShout = myShout.Replace(" entered ", " " + sVerb1 + " "); }
			if ( myShout.Contains(" left ") ){ myShout = myShout.Replace(" left ", " " + sVerb2 + " "); }

			LoggingFunctions.LogServer( "Done - Town Crier" );
						
			return myShout;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogSpeak()
		{
			LoggingFunctions.LogServer( "Start - Tavern Chatter" );

			if ( !Directory.Exists( "Info" ) )
				Directory.CreateDirectory( "Info" );


			string sLog = "Logging Murderers";
			switch ( Utility.Random( 6 ))
			{
				case 0: sLog = "Logging Deaths"; break;
				case 1: sLog = "Logging Battles"; break;
				case 2: sLog = "Logging Journies"; break;
				case 3: sLog = "Logging Battles"; break;
				case 4: sLog = "Logging Journies"; break;
			};


			string sPath = "Info/murderers.txt";


			if ( sLog == "Logging Battles" ){ sPath = "Info/battles.txt"; }
			else if ( sLog == "Logging Deaths" ){ sPath = "Info/deaths.txt"; }
			else if ( sLog == "Logging Journies" ){ sPath = "Info/journies.txt"; }

			CreateFile( sPath );

			int lineCount = 1;

			string mySpeaking = "niente di interessante che accada nelle terre";

			try
			{
				lineCount = TotalLines( sPath );
			}
			catch(Exception)
			{
			}

			lineCount = Utility.RandomMinMax( 1, lineCount );
			string readLine = "";
			StreamReader reader = null;
			int nWhichLine = 0;
			int nLine = 1;
			try
			{
				using (reader = new StreamReader( sPath ))
				{
					string line;

					while ((line = reader.ReadLine()) != null)
					{
						nWhichLine = nWhichLine + 1;
						if ( nWhichLine == lineCount )
						{
							readLine = line;
							string[] shoutOut = readLine.Split('#');
							foreach (string shoutOuts in shoutOut)
							{
								if ( nLine == 1 ){ nLine = 2; readLine = shoutOuts; }
							}
						}
					}
					if ( readLine != "" ){ mySpeaking = readLine; }
				}
			}
			catch(Exception)
			{
			}
			finally
			{
				if (reader != null)
					reader.Dispose();
			}

			string sVerb1 = "";
			string sVerb2 = "";
			string sVerb3 = "";
			switch ( Utility.Random( 4 ))
			{
				case 0: sVerb1 = "being seen in";		sVerb2 = "being seen leaving"; 		sVerb3 = "killing";		break;
				case 1: sVerb1 = "being spotted in";	sVerb2 = "being spotted leaving"; 	sVerb3 = "slaying";		break;
				case 2: sVerb1 = "being seen in";		sVerb2 = "being seen near"; 		sVerb3 = "besting";		break;
				case 3: sVerb1 = "being spotted in";	sVerb2 = "being spotted by"; 		sVerb3 = "slaying";		break;
			};

			mySpeaking = CronacaItaliana.ConChe( mySpeaking );   // "Gambero, ..., che ha sconfitto..."
if ( mySpeaking.Contains(" had been ") ){ mySpeaking = mySpeaking.Replace(" had been ", " being "); }
			if ( mySpeaking.Contains(" had slain ") ){ mySpeaking = mySpeaking.Replace(" had slain ", " " + sVerb3 + " "); }
			if ( mySpeaking.Contains(" had killed ") ){ mySpeaking = mySpeaking.Replace(" had killed ", " accidentally killing "); }
			if ( mySpeaking.Contains(" made a fatal mistake ") ){ mySpeaking = mySpeaking.Replace(" made a fatal mistake ", " making a fatal mistake "); }
			if ( mySpeaking.Contains(" entered ") ){ mySpeaking = mySpeaking.Replace(" entered ", " " + sVerb1 + " "); }
			if ( mySpeaking.Contains(" left ") ){ mySpeaking = mySpeaking.Replace(" left ", " " + sVerb2 + " "); }

			LoggingFunctions.LogServer( "Done - Tavern Chatter" );
						
			return mySpeaking;
		}

		public static string LogSpeakQuest()
		{
			if ( !Directory.Exists( "Info" ) )
				Directory.CreateDirectory( "Info" );

			string sLog = "Logging Quests";
			string sPath = "Info/quests.txt";

			CreateFile( sPath );

			int lineCount = 1;

			string mySpeaking = "gli avventurieri sembrano starsene tutti seduti nelle taverne";

			try
			{
				lineCount = TotalLines( sPath );
			}
			catch(Exception)
			{
			}

			lineCount = Utility.RandomMinMax( 1, lineCount );
			string readLine = "";
			StreamReader reader = null;
			int nWhichLine = 0;
			int nLine = 1;
			try
			{
				using (reader = new StreamReader( sPath ))
				{
					string line;

					while ((line = reader.ReadLine()) != null)
					{
						nWhichLine = nWhichLine + 1;
						if ( nWhichLine == lineCount )
						{
							readLine = line;
							string[] shoutOut = readLine.Split('#');
							foreach (string shoutOuts in shoutOut)
							{
								if ( nLine == 1 ){ nLine = 2; readLine = shoutOuts; }
							}
						}
					}
					if ( readLine != "" ){ mySpeaking = readLine; }
				}
			}
			catch(Exception)
			{
			}
			finally
			{
				if (reader != null)
					reader.Dispose();
			}
						
			return mySpeaking;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogRegions( Mobile m, string sRegion, string sDirection )
		{
			if ( m is PlayerMobile )
			{
				int nDifficulty = MyServerSettings.GetDifficultyLevel( m.Location, m.Map );
				string sDifficulty = "";

				if ( nDifficulty == -1 ){ sDifficulty = " (Easy)"; }
				else if ( nDifficulty == 0 ){ sDifficulty = " (Normal)"; }
				else if ( nDifficulty == 1 ){ sDifficulty = " (Difficult)"; }
				else if ( nDifficulty == 2 ){ sDifficulty = " (Challenging)"; }
				else if ( nDifficulty == 3 ){ sDifficulty = " (Hard)"; }
				else if ( nDifficulty == 4 ){ sDifficulty = " (Deadly)"; }

				if ( sDirection == "enter" )
				{
					m.SendMessage("You have entered " + sRegion + sDifficulty + "."); 
					//((PlayerMobile)m).lastdeeds = " entered " + sRegion + sDifficulty + "."; 
				}
				else { m.SendMessage("You have left " + sRegion + "."); }
			}

			if ( ( m is PlayerMobile ) && ( m.AccessLevel < AccessLevel.GameMaster ) )
			{
				if ( !m.Alive && m.QuestArrow == null ){ GhostHelper.OnGhostWalking( m ); }
				string sDateString = GetPlayerInfo.GetTodaysDate();
				string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
				if ( m.Title != null ){ sTitle = m.Title; }

				PlayerMobile pm = (PlayerMobile)m;
				////if (pm.PublicMyRunUO == true)
				//{
					string sEvent;

					// Location enter/leave journey reporting to logs/Discord is intentionally suppressed.
					// if ( sDirection == "enter" ){ sEvent = m.Name + " " + sTitle + " entered " + sRegion + "#" + sDateString; LoggingFunctions.LogEvent( sEvent, "Logging Journies" ); }
					// else { sEvent = m.Name + " " + sTitle + " left " + sRegion + "#" + sDateString; LoggingFunctions.LogEvent( sEvent, "Logging Journies" ); }
				//}
			}
			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogBattles( Mobile m, Mobile mob )
		{
			if (m == null || mob == null || mob.Blessed )
				return null;

			// Discord/realm battle reporting noise filter:
			// only report monster kills when target fame is above 16k.
			if ( mob.Fame <= 16000 )
				return null;

			string sDateString = GetPlayerInfo.GetTodaysDate();

			if ( m is PlayerMobile && mob != null )
			{
				string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
				if ( m.Title != null ){ sTitle = m.Title; }

				PlayerMobile pm = (PlayerMobile)m;

				string sKiller = mob.Name;
				string[] eachWord = sKiller.Split('[');
				int nLine = 1;
				foreach (string eachWords in eachWord)
				{
					if ( nLine == 1 ){ nLine = 2; sKiller = eachWords; }
				}
				sKiller = sKiller.TrimEnd();

				//if ( pm.PublicMyRunUO == true )
				//{
					string Killed = sKiller;
						if ( mob.Title != "" && mob.Title != null ){ Killed = Killed + " " + mob.Title; }
					string sEvent = CronacaItaliana.Riga( m, "ha sconfitto " + CronacaItaliana.Cosa( Killed ), sDateString );
					((PlayerMobile)m).lastdeeds = "killed " + Killed;
					PannelloCronaca.Boss( m, sKiller );   // cronaca del pannello e del canale Telegram
					LoggingFunctions.LogEvent( sEvent, "Logging Battles" );
				//}
				/*else
				{
					string privateEnemy = "an opponent";
					switch ( Utility.Random( 6 ) )
					{
						case 0: privateEnemy = "an opponent"; break;
						case 1: privateEnemy = "an enemy"; break;
						case 2: privateEnemy = "another"; break;
						case 3: privateEnemy = "an adversary"; break;
						case 4: privateEnemy = "a foe"; break;
						case 5: privateEnemy = "a rival"; break;
					}
					string sEvent = m.Name + " " + sTitle + " had slain " + privateEnemy + "#" + sDateString;
					LoggingFunctions.LogEvent( sEvent, "Logging Battles" );
				}*/
			}
			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogTraps( Mobile m, string sTrap )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			string sTrip = "ha fatto scattare";
			switch( Utility.Random( 7 ) )
			{
				case 0: sTrip = "ha fatto scattare";	break;
				case 1: sTrip = "ha innescato";	break;
				case 2: sTrip = "è finit" + CronacaItaliana.O( m ) + " dritt" + CronacaItaliana.O( m ) + " in";	break;
				case 3: sTrip = "è inciampat" + CronacaItaliana.O( m ) + " in";	break;
				case 4: sTrip = "è stat" + CronacaItaliana.O( m ) + " colpit" + CronacaItaliana.O( m ) + " da";	break;
				case 5: sTrip = "ha subito l'effetto di";	break;
				case 6: sTrip = "è incappat" + CronacaItaliana.O( m ) + " in";	break;
			}

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = CronacaItaliana.Riga( m, sTrip + " " + CronacaItaliana.Cosa( sTrap ), sDateString );
				((PlayerMobile)m).lastdeeds =  sTrip + " " + sTrap;
				LoggingFunctions.LogEvent( sEvent, "Logging Adventures" );
			//}

			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogVoid( Mobile m, string sTrap )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = CronacaItaliana.Riga( m, CronacaItaliana.Frase( m, sTrap ) + " ed è stat" + CronacaItaliana.O( m ) + " trasportat" + CronacaItaliana.O( m ) + " lontano", sDateString );
				((PlayerMobile)m).lastdeeds =  sTrap + ", teleporting them far away";
				LoggingFunctions.LogEvent( sEvent, "Logging Adventures" );
			//}

			return null;
		}

//final lottery speak
		public static string LogLottery( Mobile m, int purchase )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = CronacaItaliana.Riga( m, "ha speso " + purchase + " monete d'oro in biglietti della lotteria!", sDateString );
				((PlayerMobile)m).lastdeeds =  " spent " + purchase + " gold on Lottery tickets!";
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
			//}

			return null;
		}

		public static string LogInvestments( Mobile m, int goldearned, bool gain )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = "";
				if (gain)
				{
					sEvent = CronacaItaliana.Riga( m, "ha guadagnato " + goldearned + " monete d'oro con i suoi investimenti!", sDateString );
					((PlayerMobile)m).lastdeeds =  " earned " + goldearned + " gold on their investments!";
				}
				else
				{
					sEvent = CronacaItaliana.Riga( m, "ha perso " + goldearned + " monete d'oro con i suoi investimenti!", sDateString );
					((PlayerMobile)m).lastdeeds =  " lost " + goldearned + " gold on their investments!";
				}
					
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
			//}

			return null;
		}

		public static string LogWin( Mobile m, int win )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = CronacaItaliana.Riga( m, "ha vinto " + win + " monete d'oro alla lotteria!", sDateString );
				((PlayerMobile)m).lastdeeds =  " won " + win + " gold in the Lottery!";
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
			//}

			return null;
		}
		
		public static string LogLose( Mobile m, int pot )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = CronacaItaliana.Riga( m, "non ha vinto le " + pot + " monete d'oro in palio alla lotteria", sDateString );
				((PlayerMobile)m).lastdeeds =  " did not win " + pot + " gold that was up for grabs at the Lottery";
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
			//}

			return null;
		}
		
		public static string LogWench( Mobile m, int price, bool stolen)
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				if (stolen)
				{
				string sEvent = CronacaItaliana.Riga( m, "si è innamorat" + CronacaItaliana.O( m ) + " della cortigiana e le ha dato tutto il suo oro!", sDateString );
				((PlayerMobile)m).lastdeeds =  " fell in love with the Wench and gave her all their gold!";
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
				}
				else
				{
				string sEvent = CronacaItaliana.Riga( m, "ha pagato " + price + " monete per la compagnia di una cortigiana.", sDateString );
				((PlayerMobile)m).lastdeeds =  " paid " + price + " for the services of a wench.";
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
				}
			//}

			return null;
		}

		public static string LogPetSale( Mobile m, Mobile pet, int price)
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			string petname = pet.Name;
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = CronacaItaliana.Riga( m, "ha venduto " + CronacaItaliana.Cosa( petname ) + " per " + price + " monete d'oro al mediatore di animali.", sDateString );
				((PlayerMobile)m).lastdeeds =  " sold " + petname + " for " + price + " gold to the animal broker.";
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
			//}

			return null;
		}

		public static string LogBreed( Mobile m, Mobile pet, uint level)
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = CronacaItaliana.Riga( m, "ha allevato " + CronacaItaliana.Cosa( pet != null ? pet.Name : "" ) + " con un livello massimo di " + level + "!", sDateString );
				((PlayerMobile)m).lastdeeds =  " bred a " + pet + " with a maximum level of " + level + " !";
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
			//}

			return null;
		}

		public static string LogZombie( Mobile m )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = CronacaItaliana.Riga( m, "è mort" + CronacaItaliana.O( m ) + " ed è risort" + CronacaItaliana.O( m ) + " come uno zombi infetto e letale!", sDateString );
				((PlayerMobile)m).lastdeeds =  " died and rose again as a deadly infected Zombie!!";
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
			//}

			return null;
		}
		
		public static string LogStudy( Mobile m, SkillName skill, double amount )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = CronacaItaliana.Riga( m, "ha studiato " + AddestramentoItaliano.NomeItaliano( skill ) + " con impegno e l'ha migliorata di " + String.Format("{0:0.0}", amount).Replace( '.', ',' ) + " punti!", sDateString );
				((PlayerMobile)m).lastdeeds =  " studied " + skill + " assiduously and raised the skill " + String.Format("{0:0.0}", amount) + " points!";
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
			//}

			return null;
		}
			
		public static string LogCarve( Mobile m, string name )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			AetherGlobe.BalanceLevel += Utility.RandomMinMax(1, 5);
			
			PlayerMobile pm = (PlayerMobile)m;
			////if (pm.PublicMyRunUO == true)
			//{
				string sEvent = CronacaItaliana.Riga( m, "ha squartato " + CronacaItaliana.Cosa( name ) + " in un atto di pura sete di sangue", sDateString );
				((PlayerMobile)m).lastdeeds = " butchered " + name + ".  It was messy.";
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
			//}

			return null;
		}
		
		public static string LogGM( Mobile m, Skill skill )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, "è diventat" + CronacaItaliana.O( m ) + " gran maestr" + CronacaItaliana.O( m ) + " di " + AddestramentoItaliano.NomeItaliano( skill.SkillName ), sDateString );
				((PlayerMobile)m).lastdeeds =  " became a grandmaster in " + skill.Name;
				LoggingFunctions.LogEvent( sEvent, "Logging Misc" );
			}

			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogKillTile( Mobile m, string sTrap )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, "ha commesso un errore fatale con " + CronacaItaliana.Cosa( sTrap ), sDateString );
				((PlayerMobile)m).lastdeeds =  " made a fatal mistake from " + sTrap;
				LoggingFunctions.LogEvent( sEvent, "Logging Journies" );
			}

			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////


		public static string LogLoot( Mobile m, string sBox, string sType )
		{
			if (Utility.RandomDouble() < 0.25) // FInal - too many of these were being generated
			{
				string sDateString = GetPlayerInfo.GetTodaysDate();
				string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
				if ( m.Title != null ){ sTitle = m.Title; }

				string sLoot = "ha frugato in";
				switch( Utility.Random( 7 ) )
				{
					case 0: sLoot = "ha frugato in";	break;
					case 1: sLoot = "ha trovato";	break;
					case 2: sLoot = "ha scoperto";	break;
					case 3: sLoot = "ha ispezionato";	break;
					case 4: sLoot = "si è imbattut" + CronacaItaliana.O( m ) + " in";	break;
					case 5: sLoot = "ha rovistato in";	break;
					case 6: sLoot = "ha aperto";	break;
				}
				if ( sType == "boat" && Utility.Random( 5 ) == 4 )
					sLoot = "ha raggiunto per mare";
				string sArticolo = ( sBox.Length > 0 && "AEIOUaeiou".IndexOf( sBox[0] ) >= 0 ) ? "an " : "a ";

				PlayerMobile pm = (PlayerMobile)m;
				//if (pm.PublicMyRunUO == true)
				{
					string sEvent = CronacaItaliana.Riga( m, sLoot + " " + CronacaItaliana.Cosa( sArticolo + sBox ), sDateString );
					((PlayerMobile)m).lastdeeds =  " " + sLoot + " " + sBox;
					LoggingFunctions.LogEvent( sEvent, "Logging Adventures" );
				}
			}
			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogSlayingLord( Mobile m, string creature )
		{
			if ( m != null )
			{
				if ( m is BaseCreature )
					m = ((BaseCreature)m).GetMaster();

				if ( m is PlayerMobile )
				{
					string sDateString = GetPlayerInfo.GetTodaysDate();
					string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
					if ( m.Title != null ){ sTitle = m.Title; }

					string verb = "ha distrutto";
					switch( Utility.Random( 4 ) )
					{
						case 0: verb = "ha sconfitto";		break;
						case 1: verb = "ha ucciso";		break;
						case 2: verb = "ha distrutto";	break;
						case 3: verb = "ha annientato";	break;
					}

					PlayerMobile pm = (PlayerMobile)m;
					//if (pm.PublicMyRunUO == true)
					{
						string sEvent = CronacaItaliana.Riga( m, verb + " " + CronacaItaliana.Cosa( creature ), sDateString );
						((PlayerMobile)m).lastdeeds =  " " + verb + " " + creature;
						LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
					}
				}
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		public static string LogCreatedArtifact( Mobile m, string sArty )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, "ha ricevuto dagli dèi un manufatto leggendario: " + CronacaItaliana.Cosa( sArty ), sDateString );
				((PlayerMobile)m).lastdeeds =  " was granted a legendary artefact called " + sArty;
				PannelloCronaca.Manufatto( m, sArty );
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		public static string LogRuneOfVirtue( Mobile m, string side )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			string sText = "has cleansed the Runes to the Chamber of Virtue.";
				if ( side == "evil" ){ sText = "has corrupted the Runes of Virtue."; }

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, CronacaItaliana.Frase( m, sText ), sDateString );
				((PlayerMobile)m).lastdeeds = " " + sText;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		public static string LogCreatedSyth( Mobile m, string sArty )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, "ha costruito un'arma Sith chiamata " + CronacaItaliana.Cosa( sArty ), sDateString );
				((PlayerMobile)m).lastdeeds = " constructed a weapon called " + sArty;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		
			// --------------------------------------------------------------------------------------------
		public static string LogCreatedJedi( Mobile m, string sArty )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, "ha costruito un'arma Jedi chiamata " + CronacaItaliana.Cosa( sArty ), sDateString );
				((PlayerMobile)m).lastdeeds = " constructed a weapon called " + sArty;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		
		// --------------------------------------------------------------------------------------------
		public static string LogGenericQuest( Mobile m, string sText )
		{
			PannelloCronaca.Impresa( m, sText );   // cronaca del pannello e del canale Telegram

			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, CronacaItaliana.Frase( m, sText ), sDateString );
				((PlayerMobile)m).lastdeeds = " " + sText;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		public static string LogFoundItemQuest( Mobile m, string sBox )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			string sLoot = "ha scoperto";
			switch( Utility.Random( 4 ) )
			{
				case 0: sLoot = "ha trovato";		break;
				case 1: sLoot = "ha recuperato";	break;
				case 2: sLoot = "ha dissotterrato";	break;
				case 3: sLoot = "ha scoperto";	break;
			}

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, sLoot + " " + CronacaItaliana.Cosa( "the " + sBox ), sDateString );
				((PlayerMobile)m).lastdeeds = " " + sLoot + " " + sBox;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		public static string LogQuestItem( Mobile m, string sBox )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			string sLoot = "ha scoperto";
			switch( Utility.Random( 4 ) )
			{
				case 0: sLoot = "ha trovato";		break;
				case 1: sLoot = "ha recuperato";	break;
				case 2: sLoot = "ha dissotterrato";	break;
				case 3: sLoot = "ha scoperto";	break;
			}

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, sLoot + " " + CronacaItaliana.Cosa( "the " + sBox ), sDateString );
				((PlayerMobile)m).lastdeeds = " " + sLoot + " " + sBox;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		public static string LogQuestBody( Mobile m, string sBox )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			string sLoot = "ha trovato";
			switch( Utility.Random( 4 ) )
			{
				case 0: sLoot = "ha trovato";		break;
				case 1: sLoot = "ha recuperato";	break;
				case 2: sLoot = "ha dissotterrato";	break;
				case 3: sLoot = "ha disseppellito";	break;
			}

			string sBone = "le ossa";
			switch( Utility.Random( 4 ) )
			{
				case 0: sBone = "le ossa";		break;
				case 1: sBone = "il corpo";			break;
				case 2: sBone = "i resti";		break;
				case 3: sBone = "il cadavere";		break;
			}

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, sLoot + " " + sBone + " di " + CronacaItaliana.Cosa( sBox ), sDateString );
				((PlayerMobile)m).lastdeeds = " " + sLoot + " " + sBone + " of " + sBox;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		public static string LogQuestChest( Mobile m, string sBox )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			string sLoot = "ha trovato";
			switch( Utility.Random( 4 ) )
			{
				case 0: sLoot = "ha trovato";		break;
				case 1: sLoot = "ha recuperato";	break;
				case 2: sLoot = "ha dissotterrato";	break;
				case 3: sLoot = "ha disseppellito";	break;
			}

			string sChest = "nascosto";
			switch( Utility.Random( 4 ) )
			{
				case 0: sChest = "nascosto";		break;
				case 1: sChest = "perduto";		break;
				case 2: sChest = "scomparso";		break;
				case 3: sChest = "segreto";		break;
			}

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, sLoot + " il forziere " + sChest + " di " + CronacaItaliana.Cosa( sBox ), sDateString );
				((PlayerMobile)m).lastdeeds = " " + sLoot + " " + sChest + " chest of " + sBox;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		public static string LogQuestMap( Mobile m, int sLevel, string chest )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			string sLoot = "ha trovato";
			switch( Utility.Random( 4 ) )
			{
				case 0: sLoot = "ha trovato";		break;
				case 1: sLoot = "ha recuperato";	break;
				case 2: sLoot = "ha dissotterrato";	break;
				case 3: sLoot = "ha disseppellito";	break;
			}

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, sLoot + " " + CronacaItaliana.Cosa( chest ), sDateString );
				((PlayerMobile)m).lastdeeds = " " + sLoot + " " + chest;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		public static string LogQuestSea( Mobile m, int sLevel, string sShip )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			string sLoot = "ha ripescato";
			switch( Utility.Random( 4 ) )
			{
				case 0: sLoot = "ha riportato a galla";		break;
				case 1: sLoot = "ha recuperato";		break;
				case 2: sLoot = "ha tirato su";	break;
				case 3: sLoot = "ha ripescato";	break;
			}

			string sChest = "un grandioso forziere sommerso";
			switch( sLevel )
			{
				case 0: sChest = "un misero forziere sommerso";		break;
				case 1: sChest = "un semplice forziere sommerso";		break;
				case 2: sChest = "un buon forziere sommerso";			break;
				case 3: sChest = "un grande forziere sommerso";		break;
				case 4: sChest = "un eccellente forziere sommerso";	break;
				case 5: sChest = "un superbo forziere sommerso";		break;
			}

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, sLoot + " " + sChest + " da " + CronacaItaliana.Cosa( sShip ), sDateString );
				((PlayerMobile)m).lastdeeds = " " + sLoot + " " + sChest + " from " + sShip;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}
		// --------------------------------------------------------------------------------------------
		public static string LogQuestKill( Mobile m, string sBox, Mobile t )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			string sLoot = "";
			string sWho = "";
			
			if ( sBox == "bounty" || sBox == "sea" )
			{
				sWho = sBox == "sea" ? " in alto mare" : "";
				switch( Utility.Random( 4 ) )
				{
					case 0: sLoot = "ha riscosso la taglia su";	break;
					case 1: sLoot = "ha incassato la taglia su";		break;
					case 2: sLoot = "ha onorato la taglia su";		break;
					case 3: sLoot = "ha portato a termine la taglia su";	break;
				}
			}
			if ( sBox == "assassin" )
			{
				sWho = " per la gilda";
				switch( Utility.Random( 4 ) )
				{
					case 0: sLoot = "ha assassinato";		break;
					case 1: sLoot = "ha tolto di mezzo";		break;
					case 2: sLoot = "ha sistemato";		break;
					case 3: sLoot = "ha eliminato";		break;
				}
			}
			if ( sLoot.Length == 0 ) sLoot = "ha eliminato";

			sLoot = sLoot + " " + CronacaItaliana.Cosa( ( t.Name + " " + ( t.Title ?? "" ) ).Trim() );

			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, sLoot + sWho, sDateString );
				((PlayerMobile)m).lastdeeds = " " + sLoot + sWho;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}

			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogGeneric( Mobile m, string sText )
		{
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }


			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, CronacaItaliana.Frase( m, sText ), sDateString );
				((PlayerMobile)m).lastdeeds = " " + sText;
				LoggingFunctions.LogEvent( sEvent, "Logging Quests" );
			}


			return null;
		}


		/////////////////////////////////////////////////////////////////////////////////////////////////////////////


		public static string LogStandard( Mobile m, string sText )
		{
			if ( m == null || m.AccessLevel > AccessLevel.Player )
			{
				return null;
			}

			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }


			PlayerMobile pm = (PlayerMobile)m;
			//if (pm.PublicMyRunUO == true)
			{
				string sEvent = CronacaItaliana.Riga( m, CronacaItaliana.Frase( m, sText ), sDateString );
				//((PlayerMobile)m).lastdeeds = " " + sText;
				LoggingFunctions.LogEvent( sEvent, "Logging Adventures" );
			}

			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static String GetTimestamp(DateTime value)
		{
			return value.ToString("yyyy-MM-dd HH:mm:ss");
        }

		public static string LogServer ( string sText )
		{
			//String timeStamp = GetTimestamp(DateTime.UtcNow);

			//string sEvent = sText + "#" + timeStamp;
			//LoggingFunctions.LogEvent( sEvent, "Logging Server" );

			return null;
		}
		
		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogAccess( Mobile m, string sAccess )
		{
			PlayerMobile pm = (PlayerMobile)m;
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

            if ( m.AccessLevel < AccessLevel.GameMaster )
            {
				string sEvent;
				if ( sAccess == "login" )
				{
					int onlineCount = GetOnlinePlayerCount(false);
					string testo = "è entrat" + CronacaItaliana.O( m ) + " nel reame (in gioco: " + onlineCount + ")";
					sEvent = CronacaItaliana.Riga( m, testo, sDateString );
					World.Broadcast( 0x35, false, "{0} {1}", CronacaItaliana.Soggetto( m ), testo );
				}
				else
				{
					int onlineCount = GetOnlinePlayerCount(true);
					string testo = "ha lasciato il reame (in gioco: " + onlineCount + ")";
					sEvent = CronacaItaliana.Riga( m, testo, sDateString );
					World.Broadcast( 0x35, false, "{0} {1}", CronacaItaliana.Soggetto( m ), testo );
				}


				LoggingFunctions.LogEvent( sEvent, "Logging Adventures" );
            }

			return null;
		}

		private static int GetOnlinePlayerCount( bool includePendingLogoutAdjustment )
		{
			int count = 0;

			foreach ( NetState ns in NetState.Instances )
			{
				if ( ns != null && ns.Mobile != null && ns.Mobile.Player && ns.Mobile.AccessLevel <= AccessLevel.Player )
				{
					count++;
				}
			}

			if ( includePendingLogoutAdjustment && count > 0 )
			{
				count--;
			}

			return count;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogDeaths( Mobile m, Mobile mob )
		{
			if ( m != null && m is PlayerMobile && mob != null )
			{
				PlayerMobile pm = (PlayerMobile)m;
				string sDateString = GetPlayerInfo.GetTodaysDate();
				string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
				if ( m.Title != null ){ sTitle = m.Title; }

				string sKiller = mob.Name;
				string[] eachWord = sKiller.Split('[');
				int nLine = 1;
				foreach (string eachWords in eachWord)
				{
					if ( nLine == 1 ){ nLine = 2; sKiller = eachWords; }
				}
				sKiller = sKiller.TrimEnd();

				///////// PLAYER DIED SO DO SINGLE FILES //////////////////////////////////////////////////////////////////////////////////////////////////////////////////
				if ( m.AccessLevel < AccessLevel.GameMaster )
				{
					string sEvent = "";

					//if ( pm.PublicMyRunUO == true )
					//{
						if ( ( mob == m ) && ( mob != null ) )
						{
							sEvent = CronacaItaliana.Riga( m, "si è tolt" + CronacaItaliana.O( m ) + " la vita", sDateString );
						}
						else if ( ( mob != null ) && ( mob is PlayerMobile ) )
						{
							if ( mob.AccessLevel > AccessLevel.Player )
							{
								sEvent = CronacaItaliana.Riga( m, "è stat" + CronacaItaliana.O( m ) + " uccis" + CronacaItaliana.O( m ) + " da una forza sconosciuta", sDateString );
							}
							else
							{
								sEvent = CronacaItaliana.Riga( m, "è stat" + CronacaItaliana.O( m ) + " uccis" + CronacaItaliana.O( m ) + " da " + CronacaItaliana.Soggetto( mob ).TrimEnd( ',' ), sDateString );
							}
						}
						else if ( mob != null )
						{
							string kTitle = "";
							if ( mob.Title != null ){ kTitle = " " + mob.Title; }
							sEvent = CronacaItaliana.Riga( m, "è stat" + CronacaItaliana.O( m ) + " uccis" + CronacaItaliana.O( m ) + " da " + CronacaItaliana.Cosa( sKiller + kTitle ), sDateString );
						}
						else
						{
							sEvent = CronacaItaliana.Riga( m, "è mort" + CronacaItaliana.O( m ), sDateString );
						}
					/*}
					else
					{
						string privateEnemy = "an opponent";
						switch ( Utility.Random( 6 ) )
						{
							case 0: privateEnemy = "an opponent"; break;
							case 1: privateEnemy = "an enemy"; break;
							case 2: privateEnemy = "another"; break;
							case 3: privateEnemy = "an adversary"; break;
							case 4: privateEnemy = "a foe"; break;
							case 5: privateEnemy = "a rival"; break;
						}

						if ( ( mob == m ) && ( mob != null ) )
						{
							sEvent = m.Name + " " + sTitle + " had killed themselves#" + sDateString;
						}
						else if ( ( mob != null ) && ( mob is PlayerMobile ) )
						{
							string kTitle = "the " + GetPlayerInfo.GetSkillTitle( mob );
							if ( mob.Title != null ){ kTitle = mob.Title; }
							sEvent = m.Name + " " + sTitle + " had been killed by " + sKiller + " " + kTitle + "#" + sDateString;
						}
						else if ( mob != null )
						{
							sEvent = m.Name + " " + sTitle + " had been killed by " + privateEnemy + "#" + sDateString;
						}
						else
						{
							sEvent = m.Name + " " + sTitle + " had been killed#" + sDateString;
						}
					}*/
					LoggingFunctions.LogEvent( sEvent, "Logging Deaths" );
				}
			}
			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogKillers( Mobile m, int nKills )
		{
			string sEvent = "";
			string sDateString = GetPlayerInfo.GetTodaysDate();
			string sTitle = "the " + GetPlayerInfo.GetSkillTitle( m );
			if ( m.Title != null ){ sTitle = m.Title; }

			if ( m.Kills > 1){ sEvent = CronacaItaliana.Soggetto( m ) + " è ricercat" + CronacaItaliana.O( m ) + " per l'omicidio di " + m.Kills + " persone."; }
			else if ( m.Kills > 0){ sEvent = CronacaItaliana.Soggetto( m ) + " è ricercat" + CronacaItaliana.O( m ) + " per omicidio."; }

			LoggingFunctions.LogEvent( sEvent, "Logging Murderers" );

			return null;
		}

		/////////////////////////////////////////////////////////////////////////////////////////////////////////////

		public static string LogClear( string sLog )
		{
			string sPath = "Info/adventures.txt";
 
			if ( sLog == "Logging Adventures" ){ sPath = "Info/adventures.txt"; }
			else if ( sLog == "Logging Battles" ){ sPath = "Info/battles.txt"; }
			else if ( sLog == "Logging Deaths" ){ sPath = "Info/deaths.txt"; }
			else if ( sLog == "Logging Murderers" ){ sPath = "Info/murderers.txt"; }
			else if ( sLog == "Logging Journies" ){ sPath = "Info/journies.txt"; }
			else if ( sLog == "Logging Misc" ){ sPath = "Info/misc.txt"; }

			DeleteFile( sPath );

			return null;
		}
	}
}
