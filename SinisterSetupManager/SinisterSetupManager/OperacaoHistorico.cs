#nullable disable
using System;
using System.Collections.Generic;
using System.IO;

namespace SinisterSetupManager
{
    public enum TipoOperacao
    {
        MoverArquivo,
        CopiarArquivo,
        RenomearArquivo,
        DeletarArquivo,
        DeletarPasta,
        CriarPasta
    }

    public class OperacaoHistorico
    {
        public TipoOperacao Tipo { get; set; }
        public string CaminhoOrigem { get; set; }
        public string CaminhoDestino { get; set; }
        public DateTime Timestamp { get; set; }
        public string Descricao { get; set; }
        public bool FoiDesfeita { get; set; }

        public OperacaoHistorico(TipoOperacao tipo, string origem, string destino, string descricao)
        {
            Tipo = tipo;
            CaminhoOrigem = origem;
            CaminhoDestino = destino;
            Descricao = descricao;
            Timestamp = DateTime.Now;
            FoiDesfeita = false;
        }
    }

    public class HistoricoManager
    {
        private readonly Stack<OperacaoHistorico> _undoStack;
        private readonly Stack<OperacaoHistorico> _redoStack;
        private readonly int _maxHistorico;

        public int UndoCount => _undoStack.Count;
        public int RedoCount => _redoStack.Count;

        public HistoricoManager(int maxHistorico = 50)
        {
            _undoStack = new Stack<OperacaoHistorico>();
            _redoStack = new Stack<OperacaoHistorico>();
            _maxHistorico = maxHistorico;
        }

        public void AdicionarOperacao(OperacaoHistorico operacao)
        {
            _undoStack.Push(operacao);
            _redoStack.Clear(); // Limpa redo quando nova operação é adicionada

            // Manter tamanho máximo
            if (_undoStack.Count > _maxHistorico)
            {
                var temp = new Stack<OperacaoHistorico>();
                while (_undoStack.Count > 1)
                    temp.Push(_undoStack.Pop());
                _undoStack.Clear();
                while (temp.Count > 0)
                    _undoStack.Push(temp.Pop());
            }
        }

        public OperacaoHistorico ObterProximoUndo()
        {
            return _undoStack.Count > 0 ? _undoStack.Peek() : null;
        }

        public OperacaoHistorico ObterProximoRedo()
        {
            return _redoStack.Count > 0 ? _redoStack.Peek() : null;
        }

        public bool DesfazerOperacao()
        {
            if (_undoStack.Count == 0)
                return false;

            var operacao = _undoStack.Pop();
            bool sucesso = false;

            try
            {
                switch (operacao.Tipo)
                {
                    case TipoOperacao.MoverArquivo:
                        if (File.Exists(operacao.CaminhoDestino))
                        {
                            File.Move(operacao.CaminhoDestino, operacao.CaminhoOrigem, true);
                            sucesso = true;
                        }
                        break;

                    case TipoOperacao.CopiarArquivo:
                        if (File.Exists(operacao.CaminhoDestino))
                        {
                            File.Delete(operacao.CaminhoDestino);
                            sucesso = true;
                        }
                        break;

                    case TipoOperacao.RenomearArquivo:
                        if (File.Exists(operacao.CaminhoDestino))
                        {
                            File.Move(operacao.CaminhoDestino, operacao.CaminhoOrigem, true);
                            sucesso = true;
                        }
                        break;

                    case TipoOperacao.DeletarArquivo:
                        // Não é possível desfazer deleção se não tiver backup
                        sucesso = false;
                        break;

                    case TipoOperacao.DeletarPasta:
                        // Não é possível desfazer deleção se não tiver backup
                        sucesso = false;
                        break;

                    case TipoOperacao.CriarPasta:
                        if (Directory.Exists(operacao.CaminhoDestino))
                        {
                            Directory.Delete(operacao.CaminhoDestino, true);
                            sucesso = true;
                        }
                        break;
                }

                if (sucesso)
                {
                    operacao.FoiDesfeita = true;
                    _redoStack.Push(operacao);
                }
            }
            catch (Exception ex)
            {
                // Log erro mas não lançar exceção
                Console.WriteLine($"Erro ao desfazer operação: {ex.Message}");
            }

            return sucesso;
        }

        public bool RefazerOperacao()
        {
            if (_redoStack.Count == 0)
                return false;

            var operacao = _redoStack.Pop();
            bool sucesso = false;

            try
            {
                switch (operacao.Tipo)
                {
                    case TipoOperacao.MoverArquivo:
                        if (File.Exists(operacao.CaminhoOrigem))
                        {
                            File.Move(operacao.CaminhoOrigem, operacao.CaminhoDestino, true);
                            sucesso = true;
                        }
                        break;

                    case TipoOperacao.CopiarArquivo:
                        if (File.Exists(operacao.CaminhoOrigem))
                        {
                            File.Copy(operacao.CaminhoOrigem, operacao.CaminhoDestino, true);
                            sucesso = true;
                        }
                        break;

                    case TipoOperacao.RenomearArquivo:
                        if (File.Exists(operacao.CaminhoOrigem))
                        {
                            File.Move(operacao.CaminhoOrigem, operacao.CaminhoDestino, true);
                            sucesso = true;
                        }
                        break;

                    case TipoOperacao.CriarPasta:
                        if (!Directory.Exists(operacao.CaminhoDestino))
                        {
                            Directory.CreateDirectory(operacao.CaminhoDestino);
                            sucesso = true;
                        }
                        break;
                }

                if (sucesso)
                {
                    operacao.FoiDesfeita = false;
                    _undoStack.Push(operacao);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao refazer operação: {ex.Message}");
            }

            return sucesso;
        }

        public void LimparHistorico()
        {
            _undoStack.Clear();
            _redoStack.Clear();
        }

        public List<OperacaoHistorico> ObterHistoricoRecente(int quantidade = 10)
        {
            var resultado = new List<OperacaoHistorico>();
            var temp = new Stack<OperacaoHistorico>();

            while (_undoStack.Count > 0 && resultado.Count < quantidade)
            {
                var op = _undoStack.Pop();
                resultado.Add(op);
                temp.Push(op);
            }

            // Restaurar stack
            while (temp.Count > 0)
            {
                _undoStack.Push(temp.Pop());
            }

            resultado.Reverse();
            return resultado;
        }
    }
}