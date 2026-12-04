using System;
using System.Collections.Generic;
using System.Linq;
using DanfeSharp.Next.Blocos;
using DanfeSharp.Next.Graphics;
using DanfeSharp.Next.Modelo;

namespace DanfeSharp.Next
{
    public class Danfe : DocumentoAuxiliar
    {
        public DanfeViewModel ViewModel { get; private set; }

        internal BlocoCanhoto Canhoto { get; private set; }
        internal BlocoIdentificacaoEmitente IdentificacaoEmitente { get; private set; }

        internal List<BlocoBase> _Blocos;
        internal Estilo EstiloPadrao { get; private set; }

        internal List<DanfePagina> Paginas { get; private set; }

        private Boolean _FoiGerado;

        public Danfe(DanfeViewModel viewModel)
        {
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            // MOC 7.0 Anexo II, item 3.9.3: em EPEC, o campo 2 traz o protocolo de autorização do EPEC.
            if (ViewModel.IsContingenciaEpec && String.IsNullOrWhiteSpace(ViewModel.ProtocoloEpec) && String.IsNullOrWhiteSpace(ViewModel.ProtocoloAutorizacao))
                throw new InvalidOperationException("NF-e em contingência EPEC sem o protocolo de autorização do EPEC (MOC 7.0, Anexo II, item 3.9.3). Informe DanfeViewModel.ProtocoloEpec ou use DanfeViewModelCreator.DefinirProtocoloEpec com o XML do evento.");

            if (ViewModel.UsarFonteArial)
                DefinirFontes(FamiliaFonte.ArialRegular(), FamiliaFonte.ArialNegrito(), FamiliaFonte.ArialItalico());

            _Blocos = new List<BlocoBase>();
            EstiloPadrao = CriarEstiloDanfe();

            Paginas = new List<DanfePagina>();
            Canhoto = CriarBloco<BlocoCanhoto>();
            IdentificacaoEmitente = AdicionarBloco<BlocoIdentificacaoEmitente>();  
            AdicionarBloco<BlocoDestinatarioRemetente>();

            if (ViewModel.LocalRetirada != null && ViewModel.ExibirBlocoLocalRetirada)
                AdicionarBloco<BlocoLocalRetirada>();

            if (ViewModel.LocalEntrega != null && ViewModel.ExibirBlocoLocalEntrega)
                AdicionarBloco<BlocoLocalEntrega>();

            if (ViewModel.Duplicatas.Count > 0)
                AdicionarBloco<BlocoDuplicataFatura>();

            // Os rótulos dos totais usam 6 pt, o mínimo do MOC 7.0, Anexo II, item 3.7.3, nos dois leiautes. No leiaute
            // anterior, o BlocoCalculoImposto divide a linha quando os campos não cabem com esse tamanho.
            var estiloTotais = EstiloPadrao;

            if (ViewModel.UsarLeiauteReformaTributaria)
            {
                // NT 2026.010: o "Cálculo do Imposto" é dividido nos quadros de totais da Reforma Tributária.
                AdicionarBloco<BlocoTotalProdutosNota>(estiloTotais);
                AdicionarBloco<BlocoTotalIcmsIpi>(estiloTotais);
                AdicionarBloco<BlocoTotalIbsCbsIs>(estiloTotais);

                // Nos modelos da NT 2026.010, o Cálculo do ISSQN vem logo após os totais, antes do transportador.
                if (ViewModel.CalculoIssqn.Mostrar)
                    AdicionarBloco<BlocoCalculoIssqn>();
            }
            else
            {
                AdicionarBloco<BlocoCalculoImposto>(estiloTotais);
            }

            // NT 2026.010 item 4.4: no leiaute da Reforma Tributária, o quadro só aparece com dados de transporte ou volumes.
            if (!ViewModel.UsarLeiauteReformaTributaria || ViewModel.Transportadora.PossuiDadosTransporte)
                AdicionarBloco<BlocoTransportador>();

            AdicionarBloco<BlocoDadosAdicionais>(CriarEstiloDanfe(tFonteCampoConteudo: 8));

            if (ViewModel.CalculoIssqn.Mostrar && !ViewModel.UsarLeiauteReformaTributaria)
                AdicionarBloco<BlocoCalculoIssqn>();

            DefinirMetadados("DANFE", "DANFE (Documento auxiliar da NFe)", ViewModel.ChaveAcesso);

            _FoiGerado = false;
        }

        public override void Gerar()
        {
            if (_FoiGerado) throw new InvalidOperationException("O Danfe já foi gerado.");

            IdentificacaoEmitente.Logo = Logo;
            var tabela = new TabelaProdutosServicos(ViewModel, EstiloPadrao);      
                    
            while (true)
            {
                DanfePagina p = CriarPagina();

                // Os quadros da primeira folha não cabem nela e ficariam sobrepostos. Acontece com muitas duplicatas:
                // o quadro Fatura/Duplicatas não pode ir para as folhas adicionais (MOC 7.0 Anexo II, item 3.5) nem
                // omitir duplicatas (item 3.3.2, "desde que contenha todos os dados").
                if (Paginas.Count == 1 && p.RetanguloCorpo.Height < 0)
                {
                    foreach (var pagina in Paginas)
                        pagina.Gfx.Dispose();

                    throw new InvalidOperationException(MensagemQuadrosSemEspaco(-p.RetanguloCorpo.Height));
                }

                // Quando os quadros ocupam a primeira folha quase toda, a tabela de produtos começa na folha seguinte,
                // em vez de ser desenhada num espaço sem altura.
                if (p.RetanguloCorpo.Height < AlturaMinimaTabela)
                {
                    if (Paginas.Count > 1)
                    {
                        foreach (var pagina in Paginas)
                            pagina.Gfx.Dispose();

                        throw new InvalidOperationException("Os quadros do DANFE não deixam espaço para a tabela de produtos.");
                    }

                    p.Gfx.Stroke();
                    p.Gfx.Flush();
                    continue;
                }

                tabela.SetPosition(p.RetanguloCorpo.Location);
                tabela.SetSize(p.RetanguloCorpo.Size);
                tabela.Draw(p.Gfx);

                p.Gfx.Stroke();
                p.Gfx.Flush();

                if (tabela.CompletamenteDesenhada) break;

            }

            DesenharContinuacaoInformacoesComplementares();

            PreencherNumeroFolhas();

            foreach (var pagina in Paginas)
                pagina.Gfx.Dispose();

            _FoiGerado = true;

        }

        // Altura mínima, em mm, para desenhar a tabela de produtos: o cabeçalho e ao menos um item.
        internal const float AlturaMinimaTabela = 20F;

        /// <summary>
        /// Mensagem para quando os quadros não cabem na primeira folha. Com duplicatas, informa quantas cabem no
        /// quadro Fatura/Duplicatas neste leiaute e orientação.
        /// </summary>
        private String MensagemQuadrosSemEspaco(float alturaFaltante)
        {
            String leiaute = ViewModel.UsarLeiauteReformaTributaria ? "leiaute da NT 2026.010" : "leiaute anterior";
            String orientacao = ViewModel.IsRetrato ? "retrato" : "paisagem";

            String sugestao;
            if (ViewModel.IsPaisagem)
                sugestao = ViewModel.UsarLeiauteReformaTributaria ? " Use a orientação retrato ou o leiaute anterior." : " Use a orientação retrato.";
            else
                sugestao = ViewModel.UsarLeiauteReformaTributaria ? " Use o leiaute anterior." : "";

            var bloco = _Blocos.OfType<BlocoDuplicataFatura>().FirstOrDefault();
            float espaco = ViewModel.UsarLeiauteReformaTributaria ? Constantes.EspacoEntreQuadros : 0F;
            if (bloco == null || alturaFaltante > bloco.Height + espaco)
                return $"Os quadros do DANFE não cabem na primeira folha no {leiaute}, orientação {orientacao}.{sugestao}";

            int total = ViewModel.Duplicatas.Count;
            int capacidade = CapacidadeDuplicatas(bloco.Width, bloco.Height - alturaFaltante);

            return $"A NF-e tem {total} duplicatas e o quadro Fatura/Duplicatas da primeira folha comporta até {capacidade} " +
                $"no {leiaute}, orientação {orientacao}, com os demais quadros desta nota. O quadro não pode continuar nas " +
                $"folhas adicionais nem omitir duplicatas (MOC 7.0, Anexo II, itens 3.3.2 e 3.5).{sugestao}";
        }

        /// <summary>
        /// Maior quantidade de duplicatas (das primeiras da nota) cujo quadro cabe na altura informada.
        /// </summary>
        private int CapacidadeDuplicatas(float largura, float alturaMaxima)
        {
            var todas = ViewModel.Duplicatas;
            int capacidade = 0;
            try
            {
                int min = 1, max = todas.Count - 1;
                while (min <= max)
                {
                    int n = (min + max) / 2;
                    ViewModel.Duplicatas = todas.Take(n).ToList();
                    var bloco = CriarBloco<BlocoDuplicataFatura>();
                    bloco.Width = largura;

                    if (bloco.Height <= alturaMaxima)
                    {
                        capacidade = n;
                        min = n + 1;
                    }
                    else
                    {
                        max = n - 1;
                    }
                }
            }
            finally
            {
                ViewModel.Duplicatas = todas;
            }

            return capacidade;
        }

        /// <summary>
        /// MOC 7.0 Anexo II, itens 3.1.8 e 3.5: as informações complementares que não couberam no quadro da primeira
        /// folha continuam nas folhas adicionais, abaixo da identificação do emitente.
        /// </summary>
        private void DesenharContinuacaoInformacoesComplementares()
        {
            var dados = _Blocos.OfType<BlocoDadosAdicionais>().FirstOrDefault();
            if (dados == null) return;

            var linhas = new List<String>(dados.LinhasExcedentes);

            while (linhas.Count > 0)
            {
                var p = CriarPagina();
                var bloco = new BlocoContinuacaoInformacoesComplementares(ViewModel, dados.Estilo, linhas) { Width = p.RetanguloCorpo.Width };
                bloco.LimitarAltura(p.RetanguloCorpo.Height);
                bloco.SetPosition(p.RetanguloCorpo.Location);
                bloco.Draw(p.Gfx);

                p.Gfx.Stroke();
                p.Gfx.Flush();

                var resto = bloco.LinhasExcedentes;
                if (resto.Count >= linhas.Count)
                    throw new InvalidOperationException("As folhas adicionais não deixam espaço para as informações complementares.");

                linhas = new List<String>(resto);
            }
        }

        /// <summary>
        /// Estilo do DANFE; no leiaute da NT 2026.010 os campos seguem os modelos de referência (rótulo em cinza e
        /// conteúdo sem negrito, alinhado à esquerda).
        /// </summary>
        private Estilo CriarEstiloDanfe(float tFonteCampoCabecalho = 6, float tFonteCampoConteudo = 10)
        {
            var estilo = CriarEstilo(tFonteCampoCabecalho, tFonteCampoConteudo);
            estilo.CamposModeloNt2026010 = ViewModel.UsarLeiauteReformaTributaria;
            estilo.QuebrarConteudoCampos = true;
            return estilo;
        }

        private DanfePagina CriarPagina()
        {
            DanfePagina p = new DanfePagina(this);
            Paginas.Add(p);
            p.DesenharBlocos(Paginas.Count == 1);
            p.DesenharCreditos();

            // Ambiente de homologação
            // 7. O DANFE emitido para representar NF-e cujo uso foi autorizado em ambiente de
            // homologação sempre deverá conter a frase “SEM VALOR FISCAL” no quadro “Informações
            // Complementares” ou em marca d’água destacada.
            if (ViewModel.TipoAmbiente == 2)
                p.DesenharAvisoHomologacao();

            return p;
        }

        internal T CriarBloco<T>() where T : BlocoBase
        {
            return (T)Activator.CreateInstance(typeof(T), ViewModel, EstiloPadrao);
        }

        internal T CriarBloco<T>(Estilo estilo) where T : BlocoBase
        {
            return (T)Activator.CreateInstance(typeof(T), ViewModel, estilo);
        }

        internal T AdicionarBloco<T>() where T: BlocoBase
        {
            var bloco = CriarBloco<T>();
            _Blocos.Add(bloco);
            return bloco;
        }

        internal T AdicionarBloco<T>(Estilo estilo) where T : BlocoBase
        {
            var bloco = CriarBloco<T>(estilo);
            _Blocos.Add(bloco);
            return bloco;
        }

        internal void AdicionarBloco(BlocoBase bloco)
        {
            _Blocos.Add(bloco);
        }

        internal void PreencherNumeroFolhas()
        {
            int nFolhas = Paginas.Count;
            for (int i = 0; i < Paginas.Count; i++)
            {
                Paginas[i].DesenhaNumeroPaginas(i + 1, nFolhas);               
            }
        }
    }
}
