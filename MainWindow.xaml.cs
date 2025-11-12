using System.ComponentModel;
using System.Net.Http;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Lolverlay
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private const string BaseUrl = "https://127.0.0.1:2999/liveclientdata";

        // Visibility bindings
        private bool _showCs = true;
        private bool _showGpm = true;
        private bool _showDeaths = true;
        private string? _activePlayerRiotId;
        private double? _gameTimeInSeconds;
        private double? _gameTimeInMinutes;
        private List<Player>? _players;
        private Player? _enemyPlayer;
        private Player? _activePlayer;

        private readonly HttpClientHandler _handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
        };

        private readonly HttpClient _client;

        public bool ShowCS
        {
            get => _showCs;
            set
            {
                _showCs = value;
                OnPropertyChanged(nameof(ShowCS));
            }
        }

        public bool ShowGPM
        {
            get => _showGpm;
            set
            {
                _showGpm = value;
                OnPropertyChanged(nameof(ShowGPM));
            }
        }

        public bool ShowDeaths
        {
            get => _showDeaths;
            set
            {
                _showDeaths = value;
                OnPropertyChanged(nameof(ShowDeaths));
            }
        }

        private bool _editMode = false;
        private readonly DispatcherTimer _timer;

        public MainWindow()
        {
            _client = new HttpClient(_handler)
            {
                Timeout = TimeSpan.FromSeconds(5)
            };
            DataContext = this;
            InitializeComponent();

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _timer.Tick += (s, e) => PollApiAndUpdate();
            _timer.Start();
        }

        private void PollApiAndUpdate()
        {
            ActivePlayer();
            AllGameData();
            if (_activePlayerRiotId == null) return;
            System.Diagnostics.Debug.WriteLine($"creepScore: {_activePlayer.CreepScore}");
            System.Diagnostics.Debug.WriteLine($"deaths: {_activePlayer.Deaths}");
            System.Diagnostics.Debug.WriteLine($"kills: {_activePlayer.Kills}");
            System.Diagnostics.Debug.WriteLine($"assists: {_activePlayer.Assists}");
            System.Diagnostics.Debug.WriteLine($"wardScore: {_activePlayer.WardScore}");
            System.Diagnostics.Debug.WriteLine($"playerName: {_activePlayer.RiotId}");
            System.Diagnostics.Debug.WriteLine($"gameTimeInSeconds: {_gameTimeInSeconds}");
            System.Diagnostics.Debug.WriteLine($"gameTimeInMinutes: {_gameTimeInMinutes}");
            System.Diagnostics.Debug.WriteLine($"currentGold: {_activePlayer.CurrentGold}");
            System.Diagnostics.Debug.WriteLine($"itemGold: {_activePlayer.ItemGold}");
            System.Diagnostics.Debug.WriteLine($"postition: {_activePlayer.Position}");
            System.Diagnostics.Debug.WriteLine($"team: {_activePlayer.Team}");
            var kda = (_activePlayer.Kills ?? 0 + _activePlayer.Assists ?? 0) / (_activePlayer.Deaths == 0
                ? 1
                : _activePlayer.Deaths);
            System.Diagnostics.Debug.WriteLine($"kda: {kda}");
            var totalGold = _activePlayer.CurrentGold + _activePlayer.ItemGold;
            System.Diagnostics.Debug.WriteLine($"totalGold: {totalGold}");

            if (_enemyPlayer != null)
            {
                System.Diagnostics.Debug.WriteLine($"enemy creepScore: {_enemyPlayer.CreepScore}");
                System.Diagnostics.Debug.WriteLine($"enemy deaths: {_enemyPlayer.Deaths}");
                System.Diagnostics.Debug.WriteLine($"enemy kills: {_enemyPlayer.Kills}");
                System.Diagnostics.Debug.WriteLine($"enemy assists: {_enemyPlayer.Assists}");
                System.Diagnostics.Debug.WriteLine($"enemy wardScore: {_enemyPlayer.WardScore}");
                System.Diagnostics.Debug.WriteLine($"enemy playerName: {_enemyPlayer.RiotId}");
                System.Diagnostics.Debug.WriteLine($"enemy currentGold: {_enemyPlayer.CurrentGold}");
                System.Diagnostics.Debug.WriteLine($"enemy itemGold: {_enemyPlayer.ItemGold}");
                System.Diagnostics.Debug.WriteLine($"enemy postition: {_enemyPlayer.Position}");
                System.Diagnostics.Debug.WriteLine($"enemy team: {_enemyPlayer.Team}");
                var enemyKda = (_enemyPlayer.Kills ?? 0 + _enemyPlayer.Assists ?? 0) / (_enemyPlayer.Deaths == 0
                    ? 1
                    : _enemyPlayer.Deaths);

                System.Diagnostics.Debug.WriteLine($"enemy kda: {enemyKda}");
            }


            var csmin = _activePlayer.CreepScore / _gameTimeInMinutes;
            var gpm = totalGold / _gameTimeInMinutes;
            var vsm = _activePlayer.WardScore / _gameTimeInMinutes;

            CsmText.Text = $"CS/min: {csmin:F1}";
            GpmText.Text = $"Gold/min: {gpm:F1}";
            DeathsText.Text = $"Deaths: {_activePlayer.Deaths:F0}";
            KdaText.Text = $"KDA: {kda:F1}";
            VsmText.Text = $"Vision/min: {vsm:F1}";

            CsmText.Foreground = ComputeCsmIndicator(csmin);
            GpmText.Foreground = ComputeGpmIndicator(gpm);
            DeathsText.Foreground = ComputeDeathsIndicator();
            KdaText.Foreground = ComputeKdaIndicator(kda);
            VsmText.Foreground = ComputeVsmIndicator(vsm);
        }

        private SolidColorBrush ComputeVsmIndicator(double? vsm)
        {
            if (vsm == null || _activePlayer?.Position == null)
            {
                return Brushes.White;
            }

            if (_activePlayer.Position == "UTILITY")
            {
                return vsm >= 1.7 ? Brushes.LimeGreen : (vsm >= 1.2 ? Brushes.Gold : Brushes.Red);
            }

            return vsm >= 1.2 ? Brushes.LimeGreen : (vsm >= 1.0 ? Brushes.Gold : Brushes.Red);
        }

        private SolidColorBrush ComputeKdaIndicator(double? kda)
        {
            return kda >= 3.5 ? Brushes.LimeGreen : (kda >= 2.5 ? Brushes.Gold : Brushes.Red);
        }

        private SolidColorBrush ComputeDeathsIndicator()
        {
            if (_activePlayer?.Deaths == null)
            {
                return Brushes.White;
            }

            return _activePlayer.Deaths < 3
                ? Brushes.LimeGreen
                : (_activePlayer.Deaths < 5 ? Brushes.Gold : Brushes.Red);
        }

        private SolidColorBrush ComputeGpmIndicator(double? gpm)
        {
            if (gpm == null || _activePlayer?.Position == null)
            {
                return Brushes.White;
            }

            return _activePlayer.Position switch
            {
                "TOP" or "MID" or "BOTTOM" =>
                    gpm >= 350 ? Brushes.LimeGreen : (gpm >= 300 ? Brushes.Gold : Brushes.Red),
                "JUNGLE" => gpm >= 320 ? Brushes.LimeGreen : (gpm >= 270 ? Brushes.Gold : Brushes.Red),
                "UTILITY" => gpm >= 220 ? Brushes.LimeGreen : (gpm >= 180 ? Brushes.Gold : Brushes.Red),
                _ => Brushes.White
            };
        }

        private SolidColorBrush ComputeCsmIndicator(double? csmin)
        {
            if (csmin == null)
            {
                return Brushes.White;
            }

            return csmin >= 7 ? Brushes.LimeGreen : (csmin >= 6 ? Brushes.Gold : Brushes.Red);
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            _editMode = !_editMode;
            EditPanel.Visibility = _editMode ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Topmost = true;
            var workArea = SystemParameters.WorkArea;
            double rightPadding = 20; // pixels from the right edge
            double topPadding = 40; // pixels from the top edge

            // Use ActualWidth in case the window size changes or is different from set Width
            Left = workArea.Right - this.ActualWidth - rightPadding;
            Top = workArea.Top + topPadding;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string n) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

        private async void ActivePlayer()
        {
            try
            {
                var response = await _client.GetStringAsync($"{BaseUrl}/activeplayer");
                var rootJson = JObject.Parse(response);
                _activePlayerRiotId = rootJson["riotId"]?.ToString();
            }
            catch
            {
            }
        }


        private async void AllGameData()
        {
            try
            {
                var response = await _client.GetStringAsync($"{BaseUrl}/allgamedata");
                var rootJson = JObject.Parse(response);
                var currentGold = rootJson["activePlayer"]?["currentGold"]?.Value<double>() ?? 0.0;
                _activePlayerRiotId = rootJson["activePlayer"]?["riotId"]?.ToString() ?? "";
                _gameTimeInSeconds = rootJson["gameData"]?["gameTime"]?.Value<double>() ?? 0.0;
                _gameTimeInMinutes = _gameTimeInSeconds / 60;
                var allPlayers = rootJson["allPlayers"];
                if (allPlayers is not JArray allPlayersArray) return;
                var players = new List<Player>();
                foreach (var player in allPlayersArray)
                {
                    var p = new Player();
                    p.Team = player["team"]?.Value<string>();
                    p.Position = player["position"]?.Value<string>();
                    p.Kills = player["scores"]?["kills"]?.Value<int>() ?? 0;
                    p.Deaths = player["scores"]?["deaths"]?.Value<int>() ?? 0;
                    p.Assists = player["scores"]?["assists"]?.Value<int>() ?? 0;
                    p.CreepScore = player["scores"]?["creepScore"]?.Value<double>() ?? 0.0;
                    p.WardScore = player["scores"]?["wardScore"]?.Value<double>() ?? 0.0;
                    p.RiotId = player["riotId"]?.ToString();
                    var itemGold = 0;
                    var items = player["items"];
                    if (items is JArray itemsArray)
                    {
                        itemGold += (from item in itemsArray
                            let count = item["count"]?.Value<int>() ?? 1
                            let price = item["price"]?.Value<int>() ?? 0
                            select price * count).Sum();
                    }

                    p.ItemGold = itemGold;
                    players.Add(p);
                }

                _players = players;
                var activePlayer = _players.First(x => x.RiotId == _activePlayerRiotId);
                _activePlayer = activePlayer;
                _activePlayer.CurrentGold = currentGold;
                if (activePlayer.Position == null || activePlayer.Position == "NONE") return;
                _enemyPlayer = _players.First(x => x.Position == _activePlayer.Position);
            }
            catch
            {
            }
        }
    }
}