using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Graphics;
using System;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace DashSinisterApp
{
    public partial class MainPage : ContentPage
    {
        private ClientWebSocket? _clientWebSocket;
        private bool _isConectado = false;
        private int _paginaAtual = 0;
        private bool _estavaNoPit = false;

        private bool _piscarAzul = false, _estadoLedAzul = false;
        private bool _pitLimiterAtivo = false;

        // Controle de Bandeiras
        private bool _piscarBandeira = false;
        private DateTime _tempoInicioBandeira = DateTime.MinValue;
        private string _ultimaBandeira = "NONE";

        // Travas de Segurança (3 segundos)
        private bool _starterAtivo = false;
        private bool _ignitionAtivo = false;
        private bool _wipersAtivo = false; // otimista - SDK não expõe estado real do wiper, só sabemos que foi acionado

        private DateTime _ultimaMensagem = DateTime.Now;
        private int _pixelShiftX = 0, _pixelShiftY = 0;
        private string? UltimoErroPainel = null; // se o app "travar" de novo, isso guarda o motivo (ver via adb logcat, tag DOTNET)

        // Gerenciamento de Timers para evitar memory leaks
        private IDispatcherTimer? _timerPiscarRapido;
        private IDispatcherTimer? _timerPiscarBandeira;
        private IDispatcherTimer? _timerWatchdog;
        private IDispatcherTimer? _timerPixelShift;

        public MainPage()
        {
            InitializeComponent();
            DeviceDisplay.Current.KeepScreenOn = true;

            // Motor de Piscas - CreateTimer devolve um handle real (StartTimer não devolve, é void)
            _timerPiscarRapido = Application.Current?.Dispatcher.CreateTimer();
            if (_timerPiscarRapido != null)
            {
                _timerPiscarRapido.Interval = TimeSpan.FromMilliseconds(Config.LedBlinkIntervalMs);
                _timerPiscarRapido.Tick += (s, e) => EfeitoPiscarRapido();
                _timerPiscarRapido.Start();
            }

            _timerPiscarBandeira = Application.Current?.Dispatcher.CreateTimer();
            if (_timerPiscarBandeira != null)
            {
                _timerPiscarBandeira.Interval = TimeSpan.FromMilliseconds(Config.FlagBlinkIntervalMs);
                _timerPiscarBandeira.Tick += (s, e) => EfeitoPiscarBandeira();
                _timerPiscarBandeira.Start();
            }

            // Watchdog (Morte de Conexão) - armazenando referência
            _timerWatchdog = Application.Current?.Dispatcher.CreateTimer();
            if (_timerWatchdog != null)
            {
                _timerWatchdog.Interval = TimeSpan.FromSeconds(Config.WatchdogIntervalSeconds);
                _timerWatchdog.Tick += (s, e) =>
                {
                    if (_isConectado && (DateTime.Now - _ultimaMensagem).TotalMinutes >= Config.WatchdogTimeoutMinutes)
                    {
                        _isConectado = false;
                        _clientWebSocket?.Abort();
                        MainThread.BeginInvokeOnMainThread(async () =>
                        {
                            // NÃO apaga o IP salvo aqui - tenta reconectar em silêncio no
                            // mesmo IP primeiro (IniciarConexao já cai pro prompt manual sozinho
                            // se isso também falhar).
                            await IniciarConexao(silencioso: true);
                        });
                    }
                };
                _timerWatchdog.Start();
            }

            // Pixel Shift - armazenando referência
            _timerPixelShift = Application.Current?.Dispatcher.CreateTimer();
            if (_timerPixelShift != null)
            {
                _timerPixelShift.Interval = TimeSpan.FromMinutes(Config.PixelShiftIntervalMinutes);
                _timerPixelShift.Tick += (s, e) =>
                {
                    _pixelShiftX = (_pixelShiftX == 0) ? 2 : (_pixelShiftX == 2) ? -2 : 0;
                    _pixelShiftY = (_pixelShiftY == 0) ? 2 : (_pixelShiftY == 2) ? -2 : 0;
                    MainThread.BeginInvokeOnMainThread(() => { MainContentGrid.TranslationX = _pixelShiftX; MainContentGrid.TranslationY = _pixelShiftY; });
                };
                _timerPixelShift.Start();
            }
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await Task.Delay(Config.ReconnectDelayMs);
            if (!_isConectado) await IniciarConexao(silencioso: true);
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            // Limpar timers para evitar memory leaks
            _timerPiscarRapido?.Stop();
            _timerPiscarBandeira?.Stop();
            _timerWatchdog?.Stop();
            _timerPixelShift?.Stop();

            // Cancelar conexão WebSocket
            _clientWebSocket?.Abort();
            _clientWebSocket?.Dispose();
        }
        private async void BtnConectarManual_Tapped(object? sender, TappedEventArgs e) { if (!_isConectado) await IniciarConexao(silencioso: false); }
        private void BtnPrevPage_Tapped(object? sender, TappedEventArgs e) { _paginaAtual--; if (_paginaAtual < 0) _paginaAtual = 2; AtualizarVisibilidadePaginas(); }
        private void BtnNextPage_Tapped(object? sender, TappedEventArgs e) { _paginaAtual++; if (_paginaAtual > 2) _paginaAtual = 0; AtualizarVisibilidadePaginas(); }
        private void AtualizarVisibilidadePaginas() { PageDash.IsVisible = (_paginaAtual == 0); PageButtonBox.IsVisible = (_paginaAtual == 1); PagePit.IsVisible = (_paginaAtual == 2); }

        // ==========================================
        // COMUNICAÇÃO CENTRAL
        // ==========================================
        private async Task EnviarComando(string comando)
        {
            if (!_isConectado || _clientWebSocket == null || _clientWebSocket.State != WebSocketState.Open)
            {
                Debug.WriteLine($"[WARN] Tentativa de enviar comando sem conexão: {comando}");
                return;
            }

            try
            {
                var bytes = Encoding.UTF8.GetBytes(comando);
                await _clientWebSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
                Debug.WriteLine($"[INFO] Comando enviado: {comando}");
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine($"[WARN] Envio de comando cancelado: {comando}");
            }
            catch (WebSocketException ex)
            {
                Debug.WriteLine($"[ERROR] Erro de WebSocket ao enviar '{comando}': {ex.Message}");
                await HandleConnectionError();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] Erro ao enviar comando '{comando}': {ex.Message}");
            }
        }

        private async Task HandleConnectionError()
        {
            _isConectado = false;
            _clientWebSocket?.Abort();
            _clientWebSocket?.Dispose();
            _clientWebSocket = null;

            // NÃO apaga o IP salvo aqui - um erro transitório de conexão não significa
            // que o IP mudou. Tenta reconectar em silêncio no mesmo IP primeiro;
            // IniciarConexao já cai para o modo manual sozinho se isso também falhar.
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await IniciarConexao(silencioso: true);
            });
        }

        private async void BtnCommand_Tapped(object? sender, TappedEventArgs e)
        {
            if (sender is Border btn) { await btn.ScaleTo(0.9, 50); await btn.ScaleTo(1.0, 50); }

            if (e.Parameter is string comando)
            {
                if (comando == "FLASH")
                {
                    _ = Task.Run(async () =>
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            MainThread.BeginInvokeOnMainThread(() => { IconFlash.TextColor = Color.FromArgb("#3399ff"); BtnFlash.BackgroundColor = Color.FromArgb("#0044cc"); });
                            await Task.Delay(70);
                            MainThread.BeginInvokeOnMainThread(() => { IconFlash.TextColor = Colors.White; BtnFlash.BackgroundColor = Color.FromArgb("#0a0a0a"); });
                            await Task.Delay(70);
                        }
                    });
                }

                // WIPERS: SDK não confirma estado real do wiper, então é um toggle local
                // (otimista) - acende/apaga no toque, junto com o envio do comando.
                if (comando == "WIPERS")
                {
                    _wipersAtivo = !_wipersAtivo;
                    BtnWipers.BackgroundColor = _wipersAtivo ? Color.FromArgb("#0044cc") : Color.FromArgb("#0a0a0a");
                    BtnWipers.Stroke = _wipersAtivo ? Color.FromArgb("#3399ff") : Color.FromArgb("#660000");
                    IconWipers.TextColor = _wipersAtivo ? Colors.White : Color.FromArgb("#cccccc");
                }

                // Tratamento inteligente do composto (verificando qual está na tela para enviar o oposto)
                if (comando == "TOGGLE_COMPOUND")
                {
                    string cmdToPC = LblCompound.Text.Contains("WET") ? "COMPOUND_SLICK" : "COMPOUND_WET";
                    await EnviarComando(cmdToPC);
                }
                else
                {
                    await EnviarComando(comando);
                }
            }
        }

        // ==========================================
        // TRAVAS DE SEGURANÇA (3 SEGUNDOS HOLD)
        // ==========================================

        private void BtnStarter_Pressed(object? sender, PointerEventArgs e)
        {
            double maxW = BtnStarter.Width;
            FillStarter.WidthRequest = 0;
            FillStarter.BackgroundColor = Color.FromArgb("#cc0000"); // Barra enchendo (vermelho)
            IconStarter.TextColor = Colors.White;

            // Animação de 3000ms até 100% da largura do botão
            FillStarter.Animate("HoldStarter", new Animation(v => FillStarter.WidthRequest = v, 0, maxW), 16, Config.PitSafetyHoldMs, Easing.Linear, async (v, c) =>
            {
                _starterAtivo = true;
                FillStarter.BackgroundColor = Color.FromArgb("#00cc44"); // Verde de Sucesso
                IconStarter.TextColor = Colors.Black;
                await EnviarComando("STARTER_DOWN");
            });
        }

        private async void BtnStarter_Released(object? sender, PointerEventArgs e)
        {
            // Aborta se soltar antes
            FillStarter.AbortAnimation("HoldStarter");

            // Se os 3 segundos completaram, manda o comando para soltar a tecla
            if (_starterAtivo)
            {
                await EnviarComando("STARTER_UP");
                _starterAtivo = false;
            }

            FillStarter.WidthRequest = 0;
            IconStarter.TextColor = Colors.White;
        }

        private void BtnIgnition_Pressed(object? sender, PointerEventArgs e)
        {
            double maxW = BtnIgnition.Width;
            FillIgnition.WidthRequest = 0;
            FillIgnition.BackgroundColor = Color.FromArgb("#cc0000");
            IconIgnition.TextColor = Colors.White;

            FillIgnition.Animate("HoldIgnition", new Animation(v => FillIgnition.WidthRequest = v, 0, maxW), 16, Config.PitSafetyHoldMs, Easing.Linear, async (v, c) =>
            {
                _ignitionAtivo = true;
                FillIgnition.BackgroundColor = Color.FromArgb("#00cc44");
                IconIgnition.TextColor = Colors.Black;
                await EnviarComando("IGNITION_DOWN");
            });
        }

        private async void BtnIgnition_Released(object? sender, PointerEventArgs e)
        {
            FillIgnition.AbortAnimation("HoldIgnition");

            if (_ignitionAtivo)
            {
                await EnviarComando("IGNITION_UP");
                _ignitionAtivo = false;
            }

            FillIgnition.WidthRequest = 0;
            IconIgnition.TextColor = Colors.White;
        }

        // ==========================================
        // EFEITOS E TELEMETRIA
        // ==========================================

        private int _faseCorPitLimiter = 0;

        private void EfeitoPiscarRapido()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (_piscarAzul) { _estadoLedAzul = !_estadoLedAzul; Color cor = _estadoLedAzul ? Color.FromArgb("#0066ff") : Color.FromArgb("#000000"); BoxView[] leds = { Led1, Led2, Led3, Led4, Led5, Led6, Led7, Led8, Led9, Led10 }; foreach (var led in leds) led.Color = cor; }
                if (_pitLimiterAtivo)
                {
                    _faseCorPitLimiter = (_faseCorPitLimiter + 1) % 3;
                    BorderPitLimiter.BackgroundColor = _faseCorPitLimiter switch
                    {
                        0 => Color.FromArgb("#cc0000"),
                        1 => Color.FromArgb("#0066ff"),
                        _ => Colors.White
                    };
                    BorderPitLimiter.Stroke = Colors.White;
                }
                else { BorderPitLimiter.BackgroundColor = Color.FromArgb("#0a0a0a"); BorderPitLimiter.Stroke = Color.FromArgb("#660000"); }
            });
        }

        private void EfeitoPiscarBandeira()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (_piscarBandeira)
                {
                    if ((DateTime.Now - _tempoInicioBandeira).TotalSeconds >= 3) { _piscarBandeira = false; FlagOverlay.IsVisible = false; }
                    else { FlagOverlay.IsVisible = !FlagOverlay.IsVisible; }
                }
            });
        }

        private async Task IniciarConexao(bool silencioso)
        {
            string ipSalvo = Preferences.Default.Get("UltimoIP", "");
            if (!silencioso || string.IsNullOrEmpty(ipSalvo))
            {
                ipSalvo = await DisplayPromptAsync("Conectar ao iRacing", "Digite o IP do PC:", "Conectar", "Cancelar", Config.DefaultIpPrefix, -1, null, ipSalvo);
                if (string.IsNullOrWhiteSpace(ipSalvo)) return;
            }

            // Validar formato do IP
            if (!IsValidIpAddress(ipSalvo))
            {
                await DisplayAlert("Erro", "IP inválido. Use formato: 192.168.x.x", "OK");
                if (!silencioso) await IniciarConexao(silencioso: false);
                return;
            }

            _clientWebSocket = new ClientWebSocket();
            try
            {
                await _clientWebSocket.ConnectAsync(new Uri($"ws://{ipSalvo}:{Config.WebSocketPort}"), CancellationToken.None);
                _isConectado = true;
                _ultimaMensagem = DateTime.Now;
                Preferences.Default.Set("UltimoIP", ipSalvo);
                _ = Task.Run(ReceberTelemetria);
                Debug.WriteLine($"[INFO] Conectado ao servidor: {ipSalvo}:{Config.WebSocketPort}");
            }
            catch (WebSocketException ex)
            {
                Debug.WriteLine($"[ERROR] Erro de WebSocket ao conectar: {ex.Message}");
                if (!silencioso) await DisplayAlert("Erro de Conexão", $"Não foi possível conectar ao servidor: {ex.Message}", "OK");
                if (silencioso) await IniciarConexao(silencioso: false);
            }
            catch (TaskCanceledException)
            {
                Debug.WriteLine("[WARN] Conexão cancelada pelo usuário");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] Erro ao conectar ao servidor {ipSalvo}:{Config.WebSocketPort}: {ex.Message}");
                if (!silencioso) await DisplayAlert("Erro", $"Erro ao conectar: {ex.Message}", "OK");
                if (silencioso) await IniciarConexao(silencioso: false);
            }
        }

        private bool IsValidIpAddress(string ip)
        {
            if (string.IsNullOrWhiteSpace(ip)) return false;
            var parts = ip.Split('.');
            if (parts.Length != 4) return false;
            return parts.All(part => byte.TryParse(part, out _));
        }

        private async Task ReceberTelemetria()
        {
            var buffer = new byte[8192];
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };

            // Acumula os fragmentos de UMA mensagem aqui até vir o EndOfMessage.
            // Em Wi-Fi (PC <-> tablet, ao contrário de localhost) é comum uma mensagem
            // chegar em mais de um pedaço; sem isso, cada pedaço era tratado como se
            // já fosse o JSON inteiro, e o parse falhava silenciosamente (frame perdido).
            using var messageStream = new MemoryStream();

            while (_clientWebSocket != null && _clientWebSocket.State == WebSocketState.Open)
            {
                try
                {
                    messageStream.SetLength(0);
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await _clientWebSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                        if (result.MessageType == WebSocketMessageType.Close) break;
                        messageStream.Write(buffer, 0, result.Count);
                    }
                    while (!result.EndOfMessage);

                    if (result.MessageType == WebSocketMessageType.Close) break;

                    _ultimaMensagem = DateTime.Now;
                    messageStream.Position = 0;
                    string json = Encoding.UTF8.GetString(messageStream.ToArray());
                    try
                    {
                        var data = JsonSerializer.Deserialize<TelemetryData>(json, options);
                        if (data != null)
                        {
                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                try { AtualizarPainel(data); }
                                catch (Exception exUi)
                                {
                                    // Isso roda depois, fora do try/catch do loop de recebimento -
                                    // sem isso aqui, um erro nessa hora travava a UI em silêncio
                                    // (parecia "parou de comunicar" sem nenhum erro visível).
                                    Debug.WriteLine($"[ERROR] Falha ao atualizar painel: {exUi.Message}");
                                    UltimoErroPainel = exUi.Message;
                                }
                            });
                        }
                    }
                    catch (JsonException ex)
                    {
                        Debug.WriteLine($"[ERROR] Erro ao deserializar telemetria: {ex.Message}");
                        Debug.WriteLine($"[DEBUG] JSON recebido: {json}");
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[ERROR] Erro ao processar telemetria: {ex.Message}");
                    }
                }
                catch (OperationCanceledException)
                {
                    Debug.WriteLine("[WARN] Recebimento de telemetria cancelado");
                    break;
                }
                catch (WebSocketException ex)
                {
                    Debug.WriteLine($"[ERROR] Erro de WebSocket ao receber telemetria: {ex.Message}");
                    break;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[ERROR] Erro no loop de telemetria: {ex.Message}");
                    break;
                }
            }

            Debug.WriteLine("[INFO] Loop de telemetria encerrado");
        }

        private void AtualizarPainel(TelemetryData d)
        {
            if (d.IsInPitLane && !_estavaNoPit) { _paginaAtual = 2; AtualizarVisibilidadePaginas(); }
            _estavaNoPit = d.IsInPitLane;

            LblMyInc.Text = $"{d.MeuIncidente}x";
            if (d.LimiteIncidentePenalty == "--") { LblIncWarn.IsVisible = false; LblIncWarnSeparator.IsVisible = false; } else { LblIncWarn.IsVisible = true; LblIncWarnSeparator.IsVisible = true; LblIncWarn.Text = $"{d.LimiteIncidentePenalty}x"; }
            LblIncDQ.Text = d.LimiteIncidenteDQ == "∞" ? "∞" : $"{d.LimiteIncidenteDQ}x";

            LblFuel.Text = $"{d.Combustivel:F1} L"; LblLapsRem.Text = d.LapsRemaining > 0 ? d.LapsRemaining.ToString("F1") : "--";
            LblPitFuel.Text = $"{d.PitFuelAdd:F1} L"; LblRepObri.Text = $"{d.PitRepairLeft:F1}s"; LblRepOpc.Text = $"{d.PitOptRepairLeft:F1}s";
            LblPenalty.Text = string.IsNullOrEmpty(d.Penalty) ? "NO PENALTY" : d.Penalty; LblPenalty.TextColor = string.IsNullOrEmpty(d.Penalty) ? Color.FromArgb("#00cc44") : Color.FromArgb("#ff3333");
            LblRpm.Text = Math.Floor(d.RPM).ToString(); LblSpeed.Text = Math.Floor(d.Velocidade).ToString();
            LblPitSpeedDisplay.Text = d.Velocidade.ToString("F1"); LblPitLimit.Text = d.PitSpeedLimit > 0 ? d.PitSpeedLimit.ToString("F1") : "--";
            LblFuelPerLap.Text = d.FuelPerLap > 0 ? $"{d.FuelPerLap:F2} L" : "--"; LblFuelToFinish.Text = d.FuelToFinish > 0 ? $"{d.FuelToFinish:F1} L" : "CALCULANDO...";

            bool trocarLF = (d.PitSvFlags & 0x0001) != 0; bool trocarRF = (d.PitSvFlags & 0x0002) != 0; bool trocarLR = (d.PitSvFlags & 0x0004) != 0; bool trocarRR = (d.PitSvFlags & 0x0008) != 0;
            bool trocandoPneus = trocarLF || trocarRF || trocarLR || trocarRR;
            BtnTiresToggle.BackgroundColor = trocandoPneus ? Color.FromArgb("#0044cc") : Color.FromArgb("#0a0a0a"); BtnTiresToggle.Stroke = trocandoPneus ? Color.FromArgb("#3399ff") : Color.FromArgb("#660000"); IconTires.TextColor = trocandoPneus ? Colors.White : Color.FromArgb("#ff3333"); LblTiresStatus.Text = trocandoPneus ? "PNEUS MARCADOS" : "PNEUS DESMARCADOS";

            bool fuelMarcado = (d.PitSvFlags & 0x0010) != 0;
            LblSelectedPitFuel.Text = $"{d.PitFuelAdd:F0} L"; LblSelectedPitFuel.TextColor = fuelMarcado ? Colors.White : Color.FromArgb("#555555");
            LblAutoFuel.Text = d.AutoFuelActive ? "AUTO (ON)" : "AUTO (OFF)"; BtnAutoFuel.BackgroundColor = d.AutoFuelActive ? Color.FromArgb("#00cc44") : Color.FromArgb("#0a0a0a"); BtnAutoFuel.Stroke = d.AutoFuelActive ? Color.FromArgb("#00ff55") : Color.FromArgb("#660000");

            bool frMarcado = (d.PitSvFlags & 0x0040) != 0; BtnFastRepair.BackgroundColor = frMarcado ? Color.FromArgb("#00cc44") : Color.FromArgb("#0a0a0a"); BtnFastRepair.Stroke = frMarcado ? Color.FromArgb("#00ff55") : Color.FromArgb("#660000");
            bool wsMarcado = (d.PitSvFlags & 0x0020) != 0; BtnTearOff.BackgroundColor = wsMarcado ? Color.FromArgb("#0044cc") : Color.FromArgb("#0a0a0a"); BtnTearOff.Stroke = wsMarcado ? Color.FromArgb("#3399ff") : Color.FromArgb("#660000");

            bool isWet = d.PitSvTireCompound > 0;
            if (!isWet) { IconCompound.Text = "\U000F0599"; IconCompound.TextColor = Color.FromArgb("#ffcc00"); LblCompound.Text = "PNEU SLICK (SECO)"; BtnCompoundToggle.BackgroundColor = Color.FromArgb("#0a0a0a"); BtnCompoundToggle.Stroke = Color.FromArgb("#660000"); }
            else { IconCompound.Text = "\U000F0596"; IconCompound.TextColor = Colors.White; LblCompound.Text = "PNEU WET (CHUVA)"; BtnCompoundToggle.BackgroundColor = Color.FromArgb("#0044cc"); BtnCompoundToggle.Stroke = Color.FromArgb("#3399ff"); }

            _pitLimiterAtivo = (d.EngineWarnings & 0x0010) != 0;

            // Motor ligado/desligado confirmado pela telemetria (RPM > 0), não só pelo gesto local.
            // Só aplica a cor de confirmação quando o botão NÃO está no meio do hold de 3s
            // (senão o vermelho/verde do hold e o do estado do motor brigam visualmente).
            if (!_ignitionAtivo)
            {
                bool motorLigado = d.RPM > 50;
                BtnIgnition.BackgroundColor = motorLigado ? Color.FromArgb("#00cc44") : Color.FromArgb("#cc0000");
                BtnIgnition.Stroke = motorLigado ? Color.FromArgb("#00ff55") : Color.FromArgb("#ff3333");
                IconIgnition.TextColor = Colors.White;
            }
            if (d.Velocidade > d.PitSpeedLimit && d.PitSpeedLimit > 0 && d.IsInPitLane) LblPitSpeedDisplay.TextColor = Color.FromArgb("#ff3333"); else LblPitSpeedDisplay.TextColor = Colors.White;
            if (d.Marcha == 0) LblGear.Text = "N"; else if (d.Marcha == -1) LblGear.Text = "R"; else LblGear.Text = d.Marcha.ToString();

            // SDK_LIMITATION: pressao ao vivo do pneu nao existe no feed publico do SDK do iRacing
            // (so no .ibt gravado). O servidor manda -1 como sentinela pra isso; mostramos "N/D"
            // em vez de "0.00", que passaria a falsa impressao de pneu vazio.
            LblTyreLfPsi.Text = d.LFPressure < 0 ? "N/D" : d.LFPressure.ToString("F2");
            LblTyreRfPsi.Text = d.RFPressure < 0 ? "N/D" : d.RFPressure.ToString("F2");
            LblTyreLrPsi.Text = d.LRPressure < 0 ? "N/D" : d.LRPressure.ToString("F2");
            LblTyreRrPsi.Text = d.RRPressure < 0 ? "N/D" : d.RRPressure.ToString("F2");
            LblTyreLfTemp.Text = $"{d.LFTemp:F0}°C"; LblTyreRfTemp.Text = $"{d.RFTemp:F0}°C"; LblTyreLrTemp.Text = $"{d.LRtemp:F0}°C"; LblTyreRrTemp.Text = $"{d.RRtemp:F0}°C";

            ProcessarLeds(d.RPM);
            ProcessarPrioridadeBandeiras(d.SessionFlags);
        }

        private void ProcessarLeds(double rpm)
        {
            _piscarAzul = rpm >= Config.ShiftPointRpm;
            if (!_piscarAzul)
            {
                double percent = Math.Min(rpm / Config.MaxRpm, 1.0);
                int ledsAtivos = (int)Math.Floor(percent * 10);
                BoxView[] leds = { Led1, Led2, Led3, Led4, Led5, Led6, Led7, Led8, Led9, Led10 };
                for (int i = 0; i < 10; i++)
                {
                    if (i < ledsAtivos)
                    {
                        if (i < 4) leds[i].Color = Color.FromArgb("#00cc44");
                        else if (i < 7) leds[i].Color = Color.FromArgb("#ffcc00");
                        else leds[i].Color = Color.FromArgb("#cc0000");
                    }
                    else leds[i].Color = Color.FromArgb("#111111");
                }
            }
        }

        private void ProcessarPrioridadeBandeiras(uint f)
        {
            string flagAtual = "NONE";
            if ((f & 0x00020000) != 0) flagAtual = "DISQUALIFY";
            else if ((f & 0x00010000) != 0) flagAtual = "BLACK";
            else if ((f & 0x00100000) != 0) flagAtual = "REPAIR";
            else if ((f & 0x00080000) != 0) flagAtual = "FURLED";
            else if ((f & 0x00000010) != 0) flagAtual = "RED";
            else if ((f & 0x00000100) != 0 || (f & 0x00008000) != 0) flagAtual = "YELLOW_WAVING";
            else if ((f & 0x00000008) != 0 || (f & 0x00004000) != 0) flagAtual = "YELLOW";
            else if ((f & 0x00000040) != 0) flagAtual = "DEBRIS";
            else if ((f & 0x00000020) != 0) flagAtual = "BLUE";
            else if ((f & 0x00000001) != 0) flagAtual = "CHECKERED";
            else if ((f & 0x00000002) != 0) flagAtual = "WHITE";
            else if ((f & 0x00000004) != 0) flagAtual = "GREEN";

            if (flagAtual == _ultimaBandeira) return;
            _ultimaBandeira = flagAtual;

            if (flagAtual == "NONE") { FlagOverlay.IsVisible = false; _piscarBandeira = false; return; }

            FlagSolidBackground.IsVisible = true; FlagStripedBackground.IsVisible = false; FlagMeatballCircle.IsVisible = false;

            _tempoInicioBandeira = DateTime.Now;
            _piscarBandeira = true;

            switch (flagAtual)
            {
                case "DISQUALIFY": FlagSolidBackground.Color = Colors.Black; LblFlagText.Text = "DISQUALIFIED"; LblFlagText.TextColor = Colors.White; break;
                case "BLACK": FlagSolidBackground.Color = Colors.Black; LblFlagText.Text = "PENALTY"; LblFlagText.TextColor = Colors.White; break;
                case "REPAIR": FlagSolidBackground.Color = Colors.Black; FlagMeatballCircle.IsVisible = true; LblFlagText.Text = "REPAIR"; LblFlagText.TextColor = Colors.White; break;
                case "FURLED": FlagSolidBackground.Color = Colors.Black; LblFlagText.Text = "WARNING\n(FURLED)"; LblFlagText.TextColor = Colors.White; break;
                case "RED": FlagSolidBackground.Color = Color.FromArgb("#cc0000"); LblFlagText.Text = "RED FLAG"; LblFlagText.TextColor = Colors.White; break;
                case "YELLOW_WAVING": FlagSolidBackground.Color = Color.FromArgb("#ffcc00"); LblFlagText.Text = "YELLOW FLAG\n(WAVING)"; LblFlagText.TextColor = Colors.Black; break;
                case "YELLOW": FlagSolidBackground.Color = Color.FromArgb("#ffcc00"); LblFlagText.Text = "YELLOW FLAG"; LblFlagText.TextColor = Colors.Black; break;
                case "DEBRIS": FlagSolidBackground.IsVisible = false; FlagStripedBackground.IsVisible = true; LblFlagText.Text = "DEBRIS"; LblFlagText.TextColor = Colors.White; break;
                case "BLUE": FlagSolidBackground.Color = Color.FromArgb("#0044cc"); LblFlagText.Text = "BLUE FLAG\n(LAPPING)"; LblFlagText.TextColor = Colors.White; break;
                case "CHECKERED": FlagSolidBackground.Color = Colors.White; LblFlagText.Text = "CHECKERED"; LblFlagText.TextColor = Colors.Black; break;
                case "WHITE": FlagSolidBackground.Color = Colors.White; LblFlagText.Text = "LAST LAP"; LblFlagText.TextColor = Colors.Black; break;
                case "GREEN": FlagSolidBackground.Color = Color.FromArgb("#00cc44"); LblFlagText.Text = "GREEN FLAG"; LblFlagText.TextColor = Colors.White; break;
            }
            FlagOverlay.IsVisible = true;
        }
    }

    public class TelemetryData
    {
        public double RPM { get; set; }
        public int Marcha { get; set; }
        public double Velocidade { get; set; }
        public double Combustivel { get; set; }
        public double LapsRemaining { get; set; }
        public double FuelPerLap { get; set; }
        public double ExactFuelToFinish { get; set; }
        public double FuelToFinish { get; set; }
        public double FuelToAdd { get; set; }
        public double PitFuelAdd { get; set; }
        public double PitRepairLeft { get; set; }
        public double PitOptRepairLeft { get; set; }
        public double LFPressure { get; set; }
        public double RFPressure { get; set; }
        public double LRPressure { get; set; }
        public double RRPressure { get; set; }
        public double LFTemp { get; set; }
        public double RFTemp { get; set; }
        public double LRtemp { get; set; }
        public double RRtemp { get; set; }
        public bool IsInPitLane { get; set; }
        public string Penalty { get; set; } = string.Empty;

        public uint SessionFlags { get; set; }
        public uint PitSvFlags { get; set; }
        public uint EngineWarnings { get; set; }
        public int PitSvTireCompound { get; set; }
        public int TrackWetness { get; set; }
        public bool AutoFuelActive { get; set; }

        public double PitSpeedLimit { get; set; }
        public int MeuIncidente { get; set; }
        public string LimiteIncidenteDQ { get; set; } = string.Empty;
        public string LimiteIncidentePenalty { get; set; } = string.Empty;
    }
}