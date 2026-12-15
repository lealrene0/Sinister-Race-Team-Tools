using System;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Filtro "1€" (One Euro Filter — Casiez, Godin, Pavlidis, 2012).
    /// É o mesmo tipo de filtro usado em tracking de mouse/gesto/VR.
    ///
    /// A ideia: suavização de média móvel fixa (o "* 0.12" ou "* userSmoothing"
    /// que existia antes) sempre tem que escolher entre "suave mas com atraso"
    /// ou "rápido mas tremendo". Este filtro resolve isso adaptando o corte do
    /// filtro passa-baixa em tempo real: quando o sinal está parado, suaviza
    /// bastante (mata o tremor); quando o sinal começa a se mover rápido
    /// (você vira a cabeça pra olhar o retrovisor), o filtro "abre" e some
    /// o atraso.
    /// </summary>
    public class OneEuroFilter
    {
        private double _minCutoff;
        private double _beta;
        private double _dCutoff;

        private bool _initialized;
        private double _xPrev;
        private double _dxPrev;
        private double _tPrev;

        /// <param name="minCutoff">
        /// Corte mínimo em Hz. Menor = mais suavização quando parado (mas mais atraso).
        /// </param>
        /// <param name="beta">
        /// Quanto o filtro "abre" conforme a velocidade do sinal aumenta.
        /// Maior = reage mais rápido a movimentos bruscos, ao custo de suavizar menos neles.
        /// </param>
        /// <param name="dCutoff">Corte usado para suavizar a estimativa de velocidade (raramente precisa mexer).</param>
        public OneEuroFilter(double minCutoff = 1.0, double beta = 0.02, double dCutoff = 1.0)
        {
            _minCutoff = minCutoff;
            _beta = beta;
            _dCutoff = dCutoff;
        }

        public void SetParameters(double minCutoff, double beta)
        {
            _minCutoff = Math.Max(0.0001, minCutoff);
            _beta = Math.Max(0.0, beta);
        }

        private static double Alpha(double cutoff, double dt)
        {
            double tau = 1.0 / (2.0 * Math.PI * cutoff);
            return 1.0 / (1.0 + tau / dt);
        }

        /// <param name="x">Valor bruto da amostra atual (ex: yaw em graus).</param>
        /// <param name="t">Timestamp em segundos (ex: Environment.TickCount64 / 1000.0).</param>
        public double Filter(double x, double t)
        {
            if (!_initialized)
            {
                _initialized = true;
                _xPrev = x;
                _dxPrev = 0;
                _tPrev = t;
                return x;
            }

            double dt = t - _tPrev;
            if (dt <= 0) dt = 1.0 / 60.0; // protege contra timestamp repetido/fora de ordem

            // 1. Estima e suaviza a "velocidade" do sinal
            double dx = (x - _xPrev) / dt;
            double edx = _dxPrev + (Alpha(_dCutoff, dt) * (dx - _dxPrev));

            // 2. Corte adaptativo: quanto mais rápido o movimento, menos suavização (menos atraso)
            double cutoff = _minCutoff + _beta * Math.Abs(edx);

            // 3. Filtro passa-baixa final aplicado ao valor
            double result = _xPrev + (Alpha(cutoff, dt) * (x - _xPrev));

            _xPrev = result;
            _dxPrev = edx;
            _tPrev = t;

            return result;
        }

        public void Reset()
        {
            _initialized = false;
        }
    }
}
