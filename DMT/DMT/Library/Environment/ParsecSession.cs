#region copyright
// This file is part of Dual Monitor Tools which is a set of tools to assist
// users with multiple monitor setups.
// Copyright (C) 2026  Benjamin DAVOULT
// 
// Dual Monitor Tools is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
// 
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <http://www.gnu.org/licenses/>.
#endregion

namespace DMT.Library.Environment
{
	using System;
	using System.IO;
	using System.Text;
	using System.Threading;

	/// <summary>
	/// Watches Parsec's log to know when someone is controlling this computer remotely.
	/// This all happens on a background thread, so a slow disk never holds up the mouse.
	/// </summary>
	class ParsecSession : IDisposable
	{
		const int PollInterval = 1000;	// in ms

		// Parsec writes to its log every couple of seconds while someone is connected,
		// so if it stops, then Parsec was closed without logging that they had left
		static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(2);

		readonly object _lock = new object();
		readonly ParsecLog _log = new ParsecLog();
		readonly StringBuilder _partialLine = new StringBuilder();
		readonly Action<bool> _changed;
		Timer _timer;
		string _path;
		long _position;
		DateTime _lastWritten;
		bool _active;

		/// <param name="changed">Called (on a background thread) when a remote session starts or ends</param>
		public ParsecSession(Action<bool> changed)
		{
			_changed = changed;
			_timer = new Timer(Poll, null, 0, Timeout.Infinite);
		}

		public void Dispose()
		{
			lock (_lock)
			{
				if (_timer != null)
				{
					_timer.Dispose();
					_timer = null;
				}
			}
		}

		void Poll(object state)
		{
			lock (_lock)
			{
				if (_timer == null)
				{
					return;
				}

				try
				{
					ReadNewLines();
				}
				catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
				{
					// try again next time
				}

				bool active = _log.Connections > 0 && DateTime.UtcNow - _lastWritten < StaleAfter;
				if (active != _active)
				{
					_active = active;
					_changed(active);
				}

				_timer.Change(PollInterval, Timeout.Infinite);
			}
		}

		void ReadNewLines()
		{
			string path = FindLog();
			if (path == null)
			{
				Restart(null);
				return;
			}

			if (path != _path)
			{
				Restart(path);
				_lastWritten = File.GetLastWriteTimeUtc(path);
			}

			using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
			{
				if (stream.Length < _position)
				{
					// Parsec starts a new log each time it starts
					Restart(path);
				}

				if (stream.Length == _position)
				{
					return;
				}

				if (_position > 0)
				{
					_lastWritten = DateTime.UtcNow;
				}

				stream.Position = _position;
				byte[] buffer = new byte[64 * 1024];
				int count;
				while ((count = stream.Read(buffer, 0, buffer.Length)) > 0)
				{
					_position += count;
					AddText(Encoding.Latin1.GetString(buffer, 0, count));
				}
			}
		}

		void AddText(string text)
		{
			int start = 0;
			int end;
			while ((end = text.IndexOf('\n', start)) >= 0)
			{
				_partialLine.Append(text, start, end - start);
				_log.AddLine(_partialLine.ToString());
				_partialLine.Clear();
				start = end + 1;
			}

			_partialLine.Append(text, start, text.Length - start);
		}

		void Restart(string path)
		{
			_path = path;
			_position = 0;
			_partialLine.Clear();
			_log.Clear();
		}

		/// <summary>
		/// Parsec can be installed for one user or for the whole computer: uses whichever log was written last
		/// </summary>
		static string FindLog()
		{
			string found = null;
			DateTime foundTime = DateTime.MinValue;
			foreach (System.Environment.SpecialFolder folder in new[] { System.Environment.SpecialFolder.ApplicationData, System.Environment.SpecialFolder.CommonApplicationData })
			{
				string path = Path.Combine(System.Environment.GetFolderPath(folder), "Parsec", "log.txt");
				if (File.Exists(path))
				{
					DateTime time = File.GetLastWriteTimeUtc(path);
					if (found == null || time > foundTime)
					{
						found = path;
						foundTime = time;
					}
				}
			}

			return found;
		}
	}
}
