using System.Text.Json;

namespace formhandler.well_fair.nl
{
    /// <summary>
    /// Remembers per form name whether the caller has switched to sending the token in the
    /// posted body. Once a form has posted its token in the body, a token in the URL is ignored
    /// for that form from then on. The list is kept in a file outside the web folder, so it
    /// survives restarts and new publishes.
    /// </summary>
    public class FormTokenSwitch
    {
        private readonly string _file;
        private readonly ILogger<FormTokenSwitch> _log;
        private readonly HashSet<string> _switched = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _lock = new();

        public FormTokenSwitch(string file, ILogger<FormTokenSwitch> log)
        {
            _file = file;
            _log = log;
            try
            {
                if (File.Exists(_file))
                {
                    foreach (var name in JsonSerializer.Deserialize<string[]>(File.ReadAllText(_file)) ?? [])
                        _switched.Add(name);
                }
                _log.LogInformation("Forms that send the token in the body (URL token ignored): {Forms} ({File})",
                    _switched.Count == 0 ? "none yet" : string.Join(", ", _switched), _file);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Could not read {File}; URL tokens stay accepted for every form", _file);
            }
        }

        public bool IsSwitched(string formname)
        {
            lock (_lock) return _switched.Contains(formname);
        }

        public void MarkSwitched(string formname)
        {
            lock (_lock)
            {
                if (!_switched.Add(formname)) return;
                _log.LogInformation("Form {Form} now sends its token in the body; its URL token is ignored from now on", formname);
                try
                {
                    File.WriteAllText(_file, JsonSerializer.Serialize(_switched.OrderBy(n => n).ToArray()));
                }
                catch (Exception ex)
                {
                    // Still switched in memory; after a restart the URL token works again until the next body post.
                    _log.LogError(ex, "Could not save {File}", _file);
                }
            }
        }
    }
}
