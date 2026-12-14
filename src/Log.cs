using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace ResetCast;

internal enum LogEvent
{
    NetworkError, HttpError, InvalidResponse, SettingsError, StateError
}

internal sealed class Log
{
    private const int Limit = 256 * 1024;
    private readonly string path;
    private readonly string previous;
    private readonly object gate = new object();

    internal Log(string directory)
    {
        path = Path.Combine(directory, "log.txt");
        previous = Path.Combine(directory, "log.old.txt");
    }

    // 원문, 예외 메시지, 인증 헤더, 계정 식별자는 입력 자체를 받지 않습니다.
    internal bool Write(LogEvent kind, int httpStatus = 0)
    {
        lock (gate)
        {
            string line = DateTime.UtcNow.ToString("u", CultureInfo.InvariantCulture) + " " + kind;
            if (httpStatus >= 100 && httpStatus <= 599)
                line += " " + httpStatus.ToString(CultureInfo.InvariantCulture);
            line += Environment.NewLine;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var file = new FileInfo(path);
                if (file.Exists && file.Length + Encoding.ASCII.GetByteCount(line) > Limit)
                {
                    File.Delete(previous);
                    File.Move(path, previous);
                }
                File.AppendAllText(path, line, Encoding.ASCII);
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
