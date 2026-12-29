using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using DanfeSharp.Next.Graphics;
using PdfSharp.Drawing;

namespace DanfeSharp.Next.NFSe
{
    /// <summary>
    /// DANFSe (Documento Auxiliar da NFS-e) do padrão nacional, em A4 retrato: DANFSe v2.1 ou, para os
    /// novos fatos geradores do IBS e da CBS, DANFSe Especial v1.0 (NT 008 v1.03.01).
    /// As medidas seguem a DANFSe gerada pelo Sistema Nacional NFS-e: uma grade de 4 colunas de 51 mm,
    /// com o título de cada quadro na primeira coluna e linhas horizontais separando os quadros.
    /// </summary>
    public class Danfse : DocumentoAuxiliar
    {
        private const float Esquerda = 3F;
        private const float Direita = 207F;
        private const float LarguraColuna = 51F;
        private const float Recuo = 1.2F;

        // Distâncias verticais, em mm, entre a linha do quadro, o rótulo e o valor de cada linha de campos.
        private const float RotuloAposLinha = 2.1F;
        private const float ValorAposRotulo = 2.7F;
        private const float EntreLinhasNormal = 6.7F;
        private const float EntreLinhasMinima = 5.7F;
        private const float LinhaTexto = 2.8F;
        private const float LinhaLista = 2.6F;

        private const float TopoCanhoto = 280.7F;
        private const float BaseCanhoto = 287.8F;

        // NT 008 (item 2.2): a DANFSe é impressa obrigatoriamente em uma única página. Quando o conteúdo não cabe,
        // o canhoto (opcional, item 2.3.4) é retirado; se ainda faltar espaço, as linhas são aproximadas, a descrição do
        // serviço é reduzida e, por último, as linhas de endereço e e-mail são suprimidas (item 2.4.5, nota 1).
        private const int MaximoLinhasDescricao = 12;

        // Registros exibidos nas listas da DANFSe Especial (NT 008, item 3.4.1, notas 5 e 6).
        private const int MaximoRegistros = 5;
        private const int MaximoBensMoveis = 10;
        private const float LimiteInformacoesComCanhoto = TopoCanhoto - 2F;
        private const float LimiteInformacoesSemCanhoto = BaseCanhoto - 2F;

        // Tamanho do nome e do endereço dos participantes (NT 008, item 2.4.5: 80 caracteres, reticências a partir de 77).
        private const int ReticenciasNomeEndereco = 77;

        public DanfseViewModel ViewModel { get; private set; }

        private readonly Fonte _Titulo;
        private readonly Fonte _TituloQuadro;
        private readonly Fonte _RotuloIdentificacao;
        private readonly Fonte _Rotulo;
        private readonly Fonte _Valor;
        private readonly Fonte _Pequena;
        private readonly Fonte _Municipio;

        private Gfx _Gfx;
        private bool _FoiGerado;

        // Durante a medição, os quadros calculam as posições sem desenhar nada.
        private bool _SoMedir;
        private bool _ExibirCanhoto = true;
        private int _LinhasDescricao = MaximoLinhasDescricao;
        private float _EntreLinhas = EntreLinhasNormal;
        private bool _ExibirEnderecos = true;

        public Danfse(DanfseViewModel viewModel)
        {
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            // NT 008, item 2.4: títulos e rótulos em Arial negrito.
            _Titulo = new Fonte(FonteNegritoArial, 9);
            _TituloQuadro = new Fonte(FonteNegritoArial, 7);
            _RotuloIdentificacao = new Fonte(FonteNegritoArial, 7);
            _Rotulo = new Fonte(FonteNegritoArial, 6);
            // NT 008, item 2.4: conteúdos em Microsoft Sans Serif.
            _Valor = new Fonte(FonteSansSerif, 7);
            _Pequena = new Fonte(FonteSansSerif, 6);
            _Municipio = new Fonte(FonteSansSerif, 8);

            // Logotipo da NFS-e, como na DANFSe oficial. AdicionarLogoImagem ou AdicionarLogoPdf o substituem.
            using (var logo = typeof(Danfse).Assembly.GetManifestResourceStream("DanfeSharp.Next.NFSe.logo_nfse.png"))
            {
                if (logo != null) AdicionarLogoImagem(logo);
            }

            DefinirMetadados("DANFSe", "DANFSe (Documento auxiliar da NFS-e)", ViewModel.ChaveAcesso);
        }

        public override void Gerar()
        {
            if (_FoiGerado) throw new InvalidOperationException("A DANFSe já foi gerada.");

            using (_Gfx = new Gfx(XGraphics.FromPdfPage(AdicionarPagina(Constantes.A4Largura, Constantes.A4Altura))))
            {
                var m = ViewModel;

                DesenharCabecalho();

                // Borda da página: 1 ponto (NT 008, item 2.2.3). Desenhada depois do fundo cinza do cabeçalho,
                // como nos títulos dos quadros; senão, ao rasterizar, o fundo cobre parte da linha de cima.
                _Gfx.SetLineWidth(1);
                _Gfx.DrawRectangle(1.8F, 1.8F, 206.4F, 293.5F);
                _Gfx.Stroke();

                float y = DesenharIdentificacao();

                AjustarParaUmaPagina(y);
                y = Quadros(y);
                QuadroInformacoesComplementares(y);
                if (_ExibirCanhoto) DesenharCanhoto();

                // Marcas d'água de cancelamento e substituição (NT 008, itens 2.5.1 e 2.5.2).
                if (m.Cancelada) DesenharMarcaDagua("CANCELADA");
                else if (m.Substituida) DesenharMarcaDagua("SUBSTITUÍDA");

                if (ImprimirCreditos)
                    _Gfx.DrawString(Creditos, new RectangleF(Esquerda, 289.5F, Direita - Esquerda, 3F), _Pequena, AlinhamentoHorizontal.Direita);
            }

            _Gfx = null;
            _FoiGerado = true;
        }

        #region Cabeçalho e identificação

        private void DesenharCabecalho()
        {
            var m = ViewModel;

            // Cabeçalho com fundo cinza claro (NT 008, item 2.2.3).
            Sombrear(new RectangleF(Esquerda, 2F, Direita - Esquerda, 12F));

            if (Logo != null)
                _Gfx.ShowXObject(Logo, new RectangleF(4.2F, 3.6F, 40.8F, 8.1F));

            String titulo = m.Especial ? "DANFSe Especial v1.0" : "DANFSe v2.1";

            if (m.IsHomologacao)
            {
                // Em homologação, "NFS-e SEM VALIDADE JURÍDICA" em vermelho, abaixo do título (NT 008, item 2.4.3).
                Centralizado(titulo, 6F, _Titulo);
                Centralizado("Documento Auxiliar da NFS-e", 9.3F, _Titulo);
                _Gfx.BeginLocalState();
                _Gfx.SetFillColor(1, 0, 0);
                Centralizado("NFS-e SEM VALIDADE JURÍDICA", 12.6F, _Titulo);
                _Gfx.EndLocalState();
            }
            else
            {
                Centralizado(titulo, 7.3F, _Titulo);
                Centralizado("Documento Auxiliar da NFS-e", 11F, _Titulo);
            }

            if (m.Especial)
            {
                // NT 008, item 3.4: no lugar do município, a informação de que não há ISSQN; sem o ambiente gerador.
                Texto("Operação Não Sujeita ao ISSQN", ColunaX(3), 6.6F, _Municipio, LarguraColuna - Recuo);
                Texto($"Tipo de Ambiente: {m.TipoAmbiente}", ColunaX(3), 11.6F, _Pequena);
            }
            else
            {
                // Sem o município emissor, o site sobe as linhas do ambiente.
                float ambiente = m.ExibirMunicipioEmissor ? 9.2F : 7.6F;
                if (m.ExibirMunicipioEmissor)
                    Texto($"Município: {m.MunicipioEmissor ?? "-"}", ColunaX(3), 6.6F, _Municipio, LarguraColuna - Recuo);
                Texto($"Ambiente Gerador: {m.AmbienteGerador}", ColunaX(3), ambiente, _Pequena);
                Texto($"Tipo de Ambiente: {m.TipoAmbiente}", ColunaX(3), ambiente + 2.4F, _Pequena);
            }

            LinhaHorizontal(14.1F);
        }

        private float DesenharIdentificacao()
        {
            var m = ViewModel;

            Campo(0, 3, 18F, "CHAVE DE ACESSO DA NFS-e", m.ChaveAcesso, _RotuloIdentificacao, 2.8F);

            Campo(0, 1, 25.1F, "NÚMERO DA NFS-e", m.Numero, _RotuloIdentificacao, 2.8F);
            Campo(1, 1, 25.1F, "COMPETÊNCIA DA NFS-e", m.Competencia.Formatar(), _RotuloIdentificacao, 2.8F);
            Campo(2, 1, 25.1F, "DATA E HORA DA EMISSÃO DA NFS-e", m.DataHoraEmissao.FormatarDataHora24(), _RotuloIdentificacao, 2.8F);

            Campo(0, 1, 32.3F, "NÚMERO DA DPS", m.NumeroDps, _RotuloIdentificacao, 2.8F);
            Campo(1, 1, 32.3F, "SÉRIE DA DPS", m.SerieDps, _RotuloIdentificacao, 2.8F);
            Campo(2, 1, 32.3F, "DATA E HORA DA EMISSÃO DA DPS", m.DataHoraEmissaoDps.FormatarDataHora24(), _RotuloIdentificacao, 2.8F);

            Sombrear(new RectangleF(Esquerda, 37.1F, LarguraColuna, 7.1F));
            Campo(0, 1, 39.4F, "EMITENTE DA NFS-e", m.Emitente, _RotuloIdentificacao, 2.8F);
            Campo(1, 1, 39.4F, "SITUAÇÃO DA NFS-e", DanfseViewModelCreator.Limitar(m.Situacao, 37), _RotuloIdentificacao, 2.8F);
            Campo(2, 1, 39.4F, "FINALIDADE", DanfseViewModelCreator.Limitar(m.Finalidade, 37), _RotuloIdentificacao, 2.8F);

            if (!String.IsNullOrWhiteSpace(m.QrCode))
            {
                // A área escura do QR Code mede 15,9 mm, como na DANFSe oficial; o lado inclui a zona de silêncio.
                var qr = new QrCode(m.QrCode, 19.3F);
                qr.SetPosition(181.55F - qr.Lado / 2, 23.75F - qr.Lado / 2);
                qr.Draw(_Gfx);
            }

            // Mesmas quebras de linha da DANFSe oficial.
            Texto("A autenticidade desta NFS-e pode ser verificada", ColunaX(3), 34.4F, _Pequena, LarguraColuna - 2 * Recuo);
            Texto("pela leitura deste código QR ou pela consulta da", ColunaX(3), 36.8F, _Pequena, LarguraColuna - 2 * Recuo);
            Texto("chave de acesso no portal nacional da NFS-e", ColunaX(3), 39.2F, _Pequena, LarguraColuna - 2 * Recuo);

            LinhaHorizontal(44.3F);
            return 44.3F;
        }

        #endregion

        #region Página única

        /// <summary>
        /// Quadros do prestador ao valor total, a partir de <paramref name="y"/>; retorna a linha que fecha o último quadro.
        /// </summary>
        private float Quadros(float y)
        {
            var m = ViewModel;

            y = QuadroPrestador(y);
            y = QuadroParticipante(y, m.Especial ? "ADQUIRENTE" : "TOMADOR / ADQUIRENTE", m.Tomador, "TOMADOR/ADQUIRENTE DA OPERAÇÃO NÃO IDENTIFICADO NA NFS-e");

            // NT 008 (item 2.3.2 e nota 3): destinatário igual ao tomador (indDest = 0 na NT 009) leva só a frase.
            y = m.DestinatarioProprioTomador
                ? Aviso(y, "O DESTINATÁRIO É O PRÓPRIO TOMADOR/ADQUIRENTE DA OPERAÇÃO")
                : QuadroParticipante(y, "DESTINATÁRIO DA OPERAÇÃO", m.Destinatario, "DESTINATÁRIO DA OPERAÇÃO NÃO IDENTIFICADO NA NFS-e", false);

            y = QuadroParticipante(y, "INTERMEDIÁRIO DA OPERAÇÃO", m.Intermediario, "INTERMEDIÁRIO DA OPERAÇÃO NÃO IDENTIFICADO NA NFS-e");
            y = QuadroServico(y);

            if (m.Especial)
            {
                // Sem o quadro do ISSQN nem o aviso, que já está no cabeçalho (NT 008, item 3.1).
                if (m.Imoveis != null) y = QuadroImoveis(y);
                if (m.BensMoveis.Count > 0) y = QuadroBensMoveis(y);
                if (m.Condominio != null) y = QuadroCondominio(y);
            }
            else
            {
                y = m.ExibirTributacaoMunicipal ? QuadroTributacaoMunicipal(y) : Aviso(y, "TRIBUTAÇÃO MUNICIPAL (ISSQN) - OPERAÇÃO NÃO SUJEITA AO ISSQN");
            }

            y = QuadroTributacaoFederal(y);
            y = QuadroIbsCbs(y);
            if (m.ExibirSimplesNacional) y = QuadroSimplesNacional(y);
            return QuadroValorTotal(y);
        }

        /// <summary>
        /// Mede os quadros antes de desenhar e faz só os ajustes necessários para que tudo, inclusive as informações
        /// complementares que não podem ser abreviadas, caiba na página. Na ordem: retira o canhoto (NT 008, item 2.3.4),
        /// aproxima as linhas, reduz a descrição (que termina com reticências) até 4 linhas e, se ainda não couber, suprime as
        /// linhas de endereço e e-mail dos participantes (item 2.4.5, nota 1), com a descrição que couber.
        /// </summary>
        private void AjustarParaUmaPagina(float inicio)
        {
            int minimo = LinhasMinimasInformacoesComplementares();
            bool Cabe() => LinhasDisponiveisInformacoes(MedirQuadros(inicio)) >= minimo;

            _ExibirCanhoto = true;
            _LinhasDescricao = MaximoLinhasDescricao;
            _EntreLinhas = EntreLinhasNormal;
            _ExibirEnderecos = true;
            if (Cabe()) return;

            _ExibirCanhoto = false;
            if (Cabe()) return;

            while (_EntreLinhas > EntreLinhasMinima)
            {
                _EntreLinhas = Math.Max(EntreLinhasMinima, _EntreLinhas - 0.1F);
                if (Cabe()) return;
            }

            while (_LinhasDescricao > 4)
            {
                _LinhasDescricao--;
                if (Cabe()) return;
            }

            // Sem os endereços, a descrição pode voltar a ter mais linhas.
            _ExibirEnderecos = false;
            _LinhasDescricao = MaximoLinhasDescricao;
            while (!Cabe() && _LinhasDescricao > 1) _LinhasDescricao--;

            // Se nem assim coube, as informações complementares ocupam o que sobrar.
        }

        private float MedirQuadros(float inicio)
        {
            _SoMedir = true;
            try { return Quadros(inicio); }
            finally { _SoMedir = false; }
        }

        /// <summary>
        /// Linhas que cabem nas informações complementares abaixo do quadro que fecha em <paramref name="fimQuadros"/>.
        /// </summary>
        private int LinhasDisponiveisInformacoes(float fimQuadros)
        {
            float primeira = fimQuadros + 2.4F + 4.3F;
            float limite = _ExibirCanhoto ? LimiteInformacoesComCanhoto : LimiteInformacoesSemCanhoto;
            return primeira > limite ? 0 : (int)((limite - primeira) / LinhaTexto) + 1;
        }

        /// <summary>
        /// Linhas das informações complementares com o texto do contribuinte reduzido ao mínimo (ou uma linha em branco, como na
        /// DANFSe oficial, sem nenhuma informação) mais as linhas fixas.
        /// </summary>
        private int LinhasMinimasInformacoesComplementares()
        {
            if (ViewModel.InformacoesComplementares == null) return 0;

            String fixas;
            String informacoes = SepararInformacoesComplementares(ViewModel.InformacoesComplementares, out fixas);
            float largura = Direita - Esquerda - 2 * Recuo;
            return Math.Max(1, ContarLinhas(AbreviarContribuinte(informacoes, 0), largura, _Valor)) + ContarLinhas(fixas, largura, _Valor);
        }

        /// <summary>
        /// Abrevia só o texto do contribuinte (xInfComp) dentro das informações complementares; os demais campos ficam
        /// completos (NT 008, item 2.1.13).
        /// </summary>
        private String AbreviarContribuinte(String informacoes, int caracteres)
        {
            String contribuinte = ViewModel.InformacoesContribuinte;
            if (informacoes == null || String.IsNullOrEmpty(contribuinte)) return informacoes;

            int i = informacoes.IndexOf(contribuinte, StringComparison.Ordinal);
            if (i < 0) return informacoes;
            return informacoes.Substring(0, i) + DanfseViewModelCreator.Limitar(contribuinte, caracteres) + informacoes.Substring(i + contribuinte.Length);
        }

        /// <summary>
        /// Maior trecho do texto do contribuinte com que as informações complementares cabem em <paramref name="linhas"/> linhas.
        /// </summary>
        private String AjustarContribuinte(String informacoes, float largura, int linhas)
        {
            if (ContarLinhas(informacoes, largura, _Valor) <= linhas) return informacoes;

            int menor = 0, maior = ViewModel.InformacoesContribuinte?.Length ?? 0;
            while (menor < maior)
            {
                int meio = (menor + maior + 1) / 2;
                if (ContarLinhas(AbreviarContribuinte(informacoes, meio), largura, _Valor) <= linhas) menor = meio;
                else maior = meio - 1;
            }
            return AbreviarContribuinte(informacoes, menor);
        }

        /// <summary>
        /// A primeira linha lógica é a das informações do contribuinte; as seguintes (totais aproximados dos tributos,
        /// percentual do Simples Nacional) são fixas e não podem ser cortadas (NT 008, item 2.4.5).
        /// </summary>
        private static String SepararInformacoesComplementares(String texto, out String fixas)
        {
            fixas = null;
            if (texto == null) return null;

            // Procura o início das linhas fixas montadas pelo DanfseViewModelCreator, e não a primeira quebra de linha,
            // porque o texto do contribuinte pode ter quebras (ex.: informações do município).
            int quebra = -1;
            foreach (var marca in new[] { "\n" + DanfseViewModelCreator.RotuloTotaisAproximados, "\n" + DanfseViewModelCreator.RotuloAliquotaSimplesNacional })
            {
                int i = texto.IndexOf(marca, StringComparison.Ordinal);
                if (i >= 0 && (quebra < 0 || i < quebra)) quebra = i;
            }
            if (quebra < 0) return texto;

            fixas = texto.Substring(quebra + 1);
            return texto.Substring(0, quebra);
        }

        private static int ContarLinhas(String texto, float largura, Fonte fonte)
        {
            if (String.IsNullOrEmpty(texto)) return 0;

            int total = 0;
            foreach (var paragrafo in texto.Replace("\r", "").Split('\n'))
            {
                if (paragrafo.Trim().Length == 0) { total++; continue; }

                var bloco = new TextBlock(paragrafo, fonte) { Width = largura };
                if (bloco.Height > 0) total += bloco.Lines.Count();
            }
            return total;
        }

        #endregion

        #region Quadros

        private float QuadroPrestador(float y)
        {
            var p = ViewModel.Prestador ?? new ParticipanteNfseViewModel();
            TituloQuadro(ViewModel.Especial ? "FORNECEDOR" : "PRESTADOR / FORNECEDOR", y);

            float r = DadosParticipante(p, y + RotuloAposLinha);

            float extra = Maior(
                Campo(0, 1, r, "Simples Nacional na Data de Competência", p.SimplesNacional),
                Campo(1, 2, r, "Regime de Apuração Tributária pelo SN", p.RegimeApuracaoSimplesNacional),
                Campo(3, 1, r, "Reg. Apur. Tributária pelo SN para IBS/CBS", p.RegimeApuracaoIbsCbsSimplesNacional));

            return FecharQuadro(r, extra);
        }

        private float QuadroParticipante(float y, String titulo, ParticipanteNfseViewModel p, String naoIdentificado, bool exibirInscricao = true)
        {
            if (p == null) return Aviso(y, naoIdentificado);

            TituloQuadro(titulo, y);
            float r = DadosParticipante(p, y + RotuloAposLinha, exibirInscricao);

            // r é o rótulo de uma próxima linha; o quadro fecha abaixo dos valores da última linha escrita.
            return FecharQuadroNoValor(r - _EntreLinhas + ValorAposRotulo);
        }

        /// <summary>
        /// Quadro reduzido a uma linha centralizada, como "TOMADOR/ADQUIRENTE DA OPERAÇÃO NÃO IDENTIFICADO NA NFS-e"
        /// (NT 008, notas 2, 3 e 4).
        /// </summary>
        private float Aviso(float y, String texto)
        {
            // Os avisos de bloco não identificado usam a fonte dos conteúdos (NT 008, item 2.4), em 7 pt.
            Centralizado(texto, y + 2.3F, _Valor);
            float fim = y + 2.95F;
            LinhaHorizontal(fim);
            return fim;
        }

        /// <summary>
        /// Escreve as linhas de dados do participante e retorna a posição do rótulo da linha seguinte. O indicador municipal não
        /// existe no quadro do destinatário (NT 008, item 2.1.5) nem na DANFSe Especial (item 3.1).
        /// </summary>
        private float DadosParticipante(ParticipanteNfseViewModel p, float r, bool exibirInscricao = true)
        {
            float extra = Maior(
                Campo(1, 1, r, "CNPJ / CPF / NIF", p.Documento),
                exibirInscricao && !ViewModel.Especial ? Campo(2, 1, r, "Indicador Municipal (Inscrição)", p.InscricaoMunicipal) : 0,
                Campo(3, 1, r, "Telefone", p.Telefone));

            r += _EntreLinhas + extra;
            extra = Maior(
                Campo(0, 2, r, "Nome / Nome Empresarial", DanfseViewModelCreator.Limitar(p.Nome, ReticenciasNomeEndereco)),
                Campo(2, 1, r, "Município / Sigla UF", p.Municipio),
                Campo(3, 1, r, "Código IBGE / CEP", p.CodigoIbgeCep));

            if (!_ExibirEnderecos) return r + _EntreLinhas + extra;

            r += _EntreLinhas + extra;
            extra = Maior(
                Campo(0, 2, r, "Endereço", DanfseViewModelCreator.Limitar(p.Endereco, ReticenciasNomeEndereco)),
                Campo(2, 2, r, "E-mail", p.Email));

            return r + _EntreLinhas + extra;
        }

        private float QuadroServico(float y)
        {
            var m = ViewModel;
            TituloQuadro(m.Especial ? "OPERAÇÃO / FORNECIMENTO" : "SERVIÇO PRESTADO", y);

            float r = y + RotuloAposLinha;
            float extra = Maior(
                Campo(1, 1, r, m.Especial ? "Código de Tributação Nacional" : "Código de Tributação Nacional / Municipal", m.CodigoTributacao),
                Campo(2, 1, r, "Código da NBS", m.CodigoNbs),
                Campo(3, 1, r, m.Especial ? "Local da Operação / Sigla UF / País" : "Local da Prestação / Sigla UF / País", m.LocalPrestacao));

            float ultima = r + ValorAposRotulo + extra;

            if (m.Especial)
            {
                // Descrições dos códigos de tributação nacional e da NBS lado a lado, sem rótulo (NT 008, item 3.4.1).
                float meia = 2 * LarguraColuna - 2 * Recuo;
                float descricoes = ultima + 4.3F;
                Paragrafo(Valor(DanfseViewModelCreator.Limitar(m.DescricaoTributacaoNacional, ReticenciasNomeEndereco)), ColunaX(0), descricoes, meia, _Valor, LinhaTexto, 1);
                Paragrafo(Valor(DanfseViewModelCreator.Limitar(m.DescricaoNbs, ReticenciasNomeEndereco)), ColunaX(2), descricoes, meia, _Valor, LinhaTexto, 1);
                ultima = descricoes;
            }
            else if (!String.IsNullOrWhiteSpace(m.DescricaoTributacaoNacional))
                // A DANFSe oficial mostra só a primeira linha da descrição do código de tributação nacional.
                ultima = Paragrafo(DanfseViewModelCreator.Limitar(m.DescricaoTributacaoNacional, 167), ColunaX(0), ultima + 4.3F, Direita - Esquerda - 2 * Recuo, _Valor, LinhaTexto, 1);

            float rotulo = ultima + 4F;

            // Suprimida quando não informada (NT 008, nota 6; na DANFSe Especial, nota 7).
            if (!String.IsNullOrWhiteSpace(m.AtividadeSimplesNacional))
                rotulo += _EntreLinhas + Campo(0, 4, rotulo, "Código da Atividade do Simples Nacional", DanfseViewModelCreator.Limitar(m.AtividadeSimplesNacional, 167));

            Texto(m.Especial ? "Descrição da Operação" : "Descrição do Serviço", ColunaX(0), rotulo, _Rotulo);
            ultima = Paragrafo(Valor(DanfseViewModelCreator.Limitar(m.DescricaoServico, 1297)), ColunaX(0), rotulo + ValorAposRotulo, Direita - Esquerda - 2 * Recuo, _Valor, LinhaTexto, _LinhasDescricao);

            return FecharQuadroNoValor(ultima);
        }

        /// <summary>
        /// Imóveis objeto da operação, na DANFSe Especial (NT 008, item 3.1.2). Os valores da locação não existem nas operações
        /// de condomínios, e a linha é suprimida sem eles (nota 7).
        /// </summary>
        private float QuadroImoveis(float y)
        {
            var i = ViewModel.Imoveis;
            TituloQuadro("IMÓVEIS OBJETO DA OPERAÇÃO", y);

            float r = y + RotuloAposLinha;
            float extra = Maior(
                Campo(1, 2, r, "Código IBGE / Município / Sigla UF", i.Municipio),
                Campo(3, 1, r, "Data de Vencimento Original", i.DataVencimentoOriginal.Formatar()));

            if (i.PercentualCopropriedade.HasValue || i.ValorTotalOperacao.HasValue || i.DescontoIncondicionado.HasValue || i.DescontoCondicionado.HasValue)
            {
                r += _EntreLinhas + extra;
                extra = Maior(
                    Campo(0, 1, r, "Percentual de Copropriedade", Percentual(i.PercentualCopropriedade)),
                    Campo(1, 1, r, "Valor Total da Operação com Bem Imóvel", Moeda(i.ValorTotalOperacao)),
                    Campo(2, 1, r, "Valor Total do Desconto Incondicionado", Moeda(i.DescontoIncondicionado)),
                    Campo(3, 1, r, "Valor Total do Desconto Condicionado", Moeda(i.DescontoCondicionado)));
            }

            if (i.Unidades.Count > 0)
            {
                r += _EntreLinhas + extra;
                extra = Maior(
                    Lista(0, 3, r, "CIB(s) / Endereço(s)", i.Unidades.Select(u => u.CibOuEndereco), MaximoRegistros),
                    Lista(3, 1, r, "Inscrição(ões) Imobiliária(s)", i.Unidades.Select(u => u.InscricaoImobiliaria), MaximoRegistros));
            }

            return FecharQuadro(r, extra);
        }

        /// <summary>
        /// Bens móveis objeto da operação, na DANFSe Especial (NT 008, item 3.1.3).
        /// </summary>
        private float QuadroBensMoveis(float y)
        {
            var bens = ViewModel.BensMoveis;
            // O título é mais largo que a coluna e não há campos ao lado.
            TituloQuadro("BENS MÓVEIS OBJETO DA OPERAÇÃO", y, LarguraColuna + 4F);

            float r = y + RotuloAposLinha + _EntreLinhas;
            float extra = Maior(
                Lista(0, 1, r, "Código NCM do(s) Bem(ns) Móvel(is)", bens.Select(b => b.Ncm), MaximoBensMoveis),
                Lista(1, 2, r, "Descrição do(s) Bem(ns) Móvel(is)", bens.Select(b => b.Descricao), MaximoBensMoveis),
                Lista(3, 1, r, "Quantidade do(s) Bem(ns) Móvel(is)", bens.Select(b => b.Quantidade), MaximoBensMoveis));

            return FecharQuadro(r, extra);
        }

        /// <summary>
        /// Operações de condomínios, na DANFSe Especial (NT 008, item 3.1.4).
        /// </summary>
        private float QuadroCondominio(float y)
        {
            var c = ViewModel.Condominio;
            TituloQuadro("OPERAÇÕES DE CONDOMÍNIOS", y);

            float r = y + RotuloAposLinha;
            float extra = Campo(3, 1, r, "Data de Vencimento Original", c.DataVencimentoOriginal.Formatar());

            if (c.Cobrancas.Count > 0)
            {
                r += _EntreLinhas + extra;
                extra = Maior(
                    Lista(0, 1, r, "Tipo(s) de Cobrança", c.Cobrancas.Select(i => i.Tipo), MaximoRegistros),
                    Lista(1, 2, r, "Descrição do(s) Tipo(s) de Cobrança", c.Cobrancas.Select(i => i.Descricao), MaximoRegistros),
                    Lista(3, 1, r, "Valor da(s) Cobrança(s)", c.Cobrancas.Select(i => Moeda(i.Valor)), MaximoRegistros));
            }

            if (c.Descontos.Count > 0)
            {
                r += _EntreLinhas + extra;
                extra = Maior(
                    Lista(0, 1, r, "Tipo(s) de Desconto", c.Descontos.Select(i => i.Tipo), MaximoRegistros),
                    Lista(1, 2, r, "Descrição do(s) Tipo(s) de Desconto", c.Descontos.Select(i => i.Descricao), MaximoRegistros),
                    Lista(3, 1, r, "Valor do(s) Desconto(s)", c.Descontos.Select(i => Moeda(i.Valor)), MaximoRegistros));
            }

            return FecharQuadro(r, extra);
        }

        private float QuadroTributacaoMunicipal(float y)
        {
            var m = ViewModel;
            TituloQuadro("TRIBUTAÇÃO MUNICIPAL (ISSQN)", y);

            float r = y + RotuloAposLinha;
            float extra = Maior(
                Campo(1, 1, r, "Tipo de Tributação do ISSQN", m.TipoTributacaoIssqn),
                Campo(2, 2, r, "Município / Sigla UF / País de Incidência do ISSQN", m.MunicipioIncidenciaIssqn));

            // Linhas exibidas só quando a nota informa algum dos campos (NT 008, nota 6).
            if (m.ExibirRegimeEspecial)
            {
                r += _EntreLinhas + extra;
                extra = Maior(
                    Campo(0, 1, r, "Regime Especial de Tributação do ISSQN", m.RegimeEspecialTributacao),
                    Campo(1, 1, r, "Tipo de Imunidade do ISSQN", DanfseViewModelCreator.Limitar(m.TipoImunidade, 37)),
                    Campo(2, 1, r, "Suspensão da Exigibilidade do ISSQN", DanfseViewModelCreator.Limitar(m.SuspensaoExigibilidade, 37)),
                    Campo(3, 1, r, "Número Processo Suspensão", m.NumeroProcessoSuspensao));
            }

            if (m.ExibirBeneficioMunicipal)
            {
                r += _EntreLinhas + extra;
                extra = Maior(
                    Campo(0, 1, r, "Benefício Municipal", m.BeneficioMunicipal),
                    Campo(1, 1, r, "Cálculo do BM", Moeda(m.CalculoBeneficioMunicipal)),
                    Campo(2, 1, r, "Total de Ajustes (Deduções/Reduções)", Moeda(m.TotalDeducoesReducoes)),
                    Campo(3, 1, r, "Desconto Incondicionado", Moeda(m.DescontoIncondicionado)));
            }

            r += _EntreLinhas + extra;
            extra = Maior(
                Campo(0, 1, r, "BC ISSQN", Moeda(m.BaseCalculoIssqn)),
                Campo(1, 1, r, "Alíquota Aplicada", Percentual(m.AliquotaIssqn)),
                Campo(2, 1, r, "Retenção do ISSQN", m.RetencaoIssqn),
                Campo(3, 1, r, "ISSQN Apurado", Moeda(m.ValorIssqn)));

            return FecharQuadro(r, extra);
        }

        private float QuadroTributacaoFederal(float y)
        {
            var m = ViewModel;
            TituloQuadro("TRIBUTAÇÃO FEDERAL (EXCETO CBS)", y);

            float r = y + RotuloAposLinha;
            float extra = Maior(
                Campo(1, 1, r, "IRRF", Moeda(m.Irrf)),
                Campo(2, 1, r, "Contribuição Previdenciária - Retida", Moeda(m.ContribuicaoPrevidenciariaRetida)),
                Campo(3, 1, r, "Contribuições Sociais - Retidas", Moeda(m.ContribuicoesSociaisRetidas)));

            if (m.ExibirPisCofins)
            {
                r += _EntreLinhas + extra;
                extra = Maior(
                    Campo(0, 1, r, "PIS - Débito Apuração Própria", Moeda(m.Pis)),
                    Campo(1, 1, r, "COFINS - Débito Apuração Própria", Moeda(m.Cofins)),
                    Campo(2, 2, r, "Descrição Contrib. Sociais - Retidas", m.DescricaoContribuicoesSociaisRetidas));
            }

            return FecharQuadro(r, extra);
        }

        private float QuadroIbsCbs(float y)
        {
            var m = ViewModel;
            TituloQuadro("TRIBUTAÇÃO IBS / CBS", y);

            float r = y + RotuloAposLinha;
            float extra = Maior(
                Campo(1, 1, r, "CST / cClassTrib", m.CstClassificacaoTributaria),
                Campo(2, 2, r, "Indicador de Operação / Código IBGE Incidência / Município Incidência / Sigla UF", m.IndicadorOperacaoIncidencia));

            r += _EntreLinhas + extra;
            extra = Maior(
                Campo(0, 1, r, "Ajustes da Base de Cálculo", Moeda(m.ExclusoesReducoesBaseCalculo)),
                Campo(1, 1, r, "Base de Cálculo Após Ajustes", Moeda(m.BaseCalculoIbsCbs)),
                Campo(2, 1, r, "Red. Alíquota IBS / Red. Alíquota CBS",
                    $"{Percentual(m.ReducaoAliquotaIbsUf)} / {Percentual(m.ReducaoAliquotaIbsMunicipio)} / {Percentual(m.ReducaoAliquotaCbs)}"),
                Campo(3, 1, r, "Alíquota - IBS UF / IBS Mun", $"{Percentual(m.AliquotaIbsUf)} / {Percentual(m.AliquotaIbsMunicipio)}"));

            r += _EntreLinhas + extra;
            extra = Maior(
                Campo(0, 1, r, "Alíq. Efetiva Municipal - IBS", Percentual(m.AliquotaEfetivaIbsMunicipio)),
                Campo(1, 1, r, "Valor Apurado Municipal - IBS", Moeda(m.ValorIbsMunicipio)),
                Campo(2, 1, r, "Alíq. Efetiva Estadual - IBS", Percentual(m.AliquotaEfetivaIbsUf)),
                Campo(3, 1, r, "Valor Apurado Estadual - IBS", Moeda(m.ValorIbsUf)));

            r += _EntreLinhas + extra;
            extra = Maior(
                Campo(0, 1, r, "Valor Total Apurado - IBS", Moeda(m.ValorIbs)),
                Campo(1, 1, r, "Alíquota - CBS", Percentual(m.AliquotaCbs)),
                Campo(2, 1, r, "Alíquota Efetiva - CBS", Percentual(m.AliquotaEfetivaCbs)),
                Campo(3, 1, r, "Valor Total Apurado - CBS", Moeda(m.ValorCbs)));

            return FecharQuadro(r, extra);
        }

        /// <summary>
        /// IBS e CBS apurados pelo Simples Nacional (NT 008, item 2.1.11). Só é desenhado quando há dados.
        /// </summary>
        private float QuadroSimplesNacional(float y)
        {
            var m = ViewModel;
            TituloQuadro("SIMPLES NACIONAL", y);

            float r = y + RotuloAposLinha;
            float extra = Campo(1, 1, r, "Receita Bruta no Simples Nacional", Moeda(m.ReceitaBrutaSimplesNacional));

            if (m.ExibirTributosSimplesNacional)
            {
                r += _EntreLinhas + extra;
                extra = Maior(
                    Campo(0, 1, r, "Alíq. Total do IBS no Simples Nacional", Percentual(m.AliquotaIbsSimplesNacional)),
                    Campo(1, 1, r, "Valor Apurado do IBS no Simples Nacional", Moeda(m.ValorIbsSimplesNacional)),
                    Campo(2, 1, r, "Alíq. da CBS no Simples Nacional", Percentual(m.AliquotaCbsSimplesNacional)),
                    Campo(3, 1, r, "Valor Apurado da CBS no Simples Nacional", Moeda(m.ValorCbsSimplesNacional)));
            }

            return FecharQuadro(r, extra);
        }

        private float QuadroValorTotal(float y)
        {
            var m = ViewModel;
            TituloQuadro("VALOR TOTAL DA NFS-e", y);

            float r = y + RotuloAposLinha;
            float extra = Maior(
                Campo(1, 1, r, m.Especial ? "VALOR DA OPER. / FORNECIMENTO" : "VALOR DA OPERAÇÃO / SERVIÇO", Moeda(m.ValorServico)),
                Campo(2, 1, r, "Desconto Incondicionado", Moeda(m.DescontoIncondicionado)),
                Campo(3, 1, r, "Desconto Condicionado", Moeda(m.DescontoCondicionado)));

            r += _EntreLinhas + extra;
            Sombrear(new RectangleF(Esquerda + 3 * LarguraColuna, r - 2F, LarguraColuna, _EntreLinhas));
            extra = Maior(
                Campo(0, 1, r, m.Especial ? "Total das Retenções Federais" : "Total das Retenções (ISSQN / Federais)", Moeda(m.TotalRetencoes)),
                Campo(1, 1, r, "VALOR LÍQUIDO DA NFS-e", Moeda(m.ValorLiquido)),
                Campo(2, 1, r, "Total do IBS/CBS", Moeda(m.TotalIbsCbs)),
                Campo(3, 1, r, "VALOR LÍQUIDO DA NFS-e + IBS/CBS", Moeda(m.ValorLiquidoComIbsCbs)));

            return FecharQuadro(r, extra);
        }

        private void QuadroInformacoesComplementares(float y)
        {
            float titulo = y + 2.4F;
            Texto("INFORMAÇÕES COMPLEMENTARES", ColunaX(0), titulo, _TituloQuadro);

            // O texto ocupa o espaço até o canhoto (ou até o rodapé, sem o canhoto). As linhas fixas (totais aproximados
            // dos tributos) ficam sempre no fim; o corte com reticências é feito só no texto do contribuinte (xInfComp).
            float primeira = titulo + 4.3F;
            float largura = Direita - Esquerda - 2 * Recuo;
            int maximo = Math.Max(1, LinhasDisponiveisInformacoes(y));

            String fixas;
            String contribuinte = SepararInformacoesComplementares(ViewModel.InformacoesComplementares, out fixas);
            if (contribuinte == null) return;

            int linhasFixas = ContarLinhas(fixas, largura, _Valor);
            int linhasContribuinte = Math.Max(1, maximo - linhasFixas);
            contribuinte = AjustarContribuinte(contribuinte, largura, linhasContribuinte);

            // Sem informações do contribuinte, a primeira linha fica em branco, como na DANFSe oficial.
            float ultima = contribuinte.Trim().Length == 0
                ? primeira
                : Paragrafo(contribuinte, ColunaX(0), primeira, largura, _Valor, LinhaTexto, linhasContribuinte);

            if (linhasFixas > 0)
                Paragrafo(fixas, ColunaX(0), ultima + LinhaTexto, largura, _Valor, LinhaTexto, linhasFixas);
        }

        private void DesenharCanhoto()
        {
            var m = ViewModel;

            _Gfx.SetLineWidth(1);
            _Gfx.DrawRectangle(new RectangleF(Esquerda, TopoCanhoto, LarguraColuna, BaseCanhoto - TopoCanhoto));
            _Gfx.DrawRectangle(new RectangleF(Esquerda + LarguraColuna, TopoCanhoto, LarguraColuna, BaseCanhoto - TopoCanhoto));
            _Gfx.DrawRectangle(new RectangleF(Esquerda + 2 * LarguraColuna, TopoCanhoto, 2 * LarguraColuna, BaseCanhoto - TopoCanhoto));
            _Gfx.Stroke();

            Texto("DATA CIENTIFICAÇÃO:", Esquerda + 1.6F, 282.9F, _Rotulo);
            Texto("IDENTIFICAÇÃO E ASSINATURA", Esquerda + LarguraColuna + 1.6F, 282.9F, _Rotulo);
            Texto("N° NFS-e / CHAVE NFS-e", Esquerda + 2 * LarguraColuna + 1.6F, 282.9F, _Rotulo);
            Texto($"{Valor(m.Numero)} / {Valor(m.ChaveAcesso)}", Esquerda + 2 * LarguraColuna + 1.6F, 285.6F, _Valor, 2 * LarguraColuna - 3.2F);
        }

        /// <summary>
        /// Marca d'água na diagonal, em Arial normal e cinza (K35), com no mínimo 50 pontos (NT 008, itens 2.5.1 e 2.5.2).
        /// </summary>
        private void DesenharMarcaDagua(String texto)
        {
            var fonte = new Fonte(FamiliaFonte.ArialRegular(), 80);
            var centro = new PointF(Constantes.A4Largura / 2F, Constantes.A4Altura / 2F);

            _Gfx.BeginLocalState();
            _Gfx.RotacionarEm(-(float)(Math.Atan2(Constantes.A4Altura, Constantes.A4Largura) * 180 / Math.PI), centro);
            _Gfx.SetFillColor(0.65, 0.65, 0.65);
            float largura = fonte.MedirLarguraTexto(texto);
            _Gfx.ShowText(texto, new PointF(centro.X - largura / 2F, centro.Y - fonte.AlturaLinha / 2F), fonte);
            _Gfx.EndLocalState();
        }

        #endregion

        #region Desenho

        private static float ColunaX(int coluna) => Esquerda + coluna * LarguraColuna + Recuo;

        private void TituloQuadro(String titulo, float y, float largura = LarguraColuna)
        {
            if (_SoMedir) return;

            // Títulos dos blocos com fundo cinza claro (NT 008, item 2.2.3). A linha do bloco é redesenhada por cima do
            // fundo, como na DANFSe oficial; senão, ao rasterizar, o fundo cobre metade da linha e ela parece mais fina.
            Sombrear(new RectangleF(Esquerda, y + 0.1F, largura, _EntreLinhas));
            LinhaHorizontal(y);
            Texto(titulo, ColunaX(0), y + 2.4F, _TituloQuadro, largura - 2 * Recuo);
        }

        /// <summary>
        /// Fundo cinza claro (5%) do cabeçalho, dos títulos dos blocos e dos campos de destaque.
        /// </summary>
        private void Sombrear(RectangleF area)
        {
            if (_SoMedir) return;

            _Gfx.BeginLocalState();
            _Gfx.SetFillColor(0.95, 0.95, 0.95);
            _Gfx.DrawRectangle(area);
            _Gfx.Fill();
            _Gfx.EndLocalState();
        }

        /// <summary>
        /// Fecha o quadro abaixo da última linha de campos, cujo rótulo está em <paramref name="ultimoRotulo"/>;
        /// <paramref name="extra"/> é a altura das linhas a mais dos valores quebrados.
        /// </summary>
        private float FecharQuadro(float ultimoRotulo, float extra) => FecharQuadroNoValor(ultimoRotulo + ValorAposRotulo + extra);

        private static float Maior(params float[] valores) => valores.Max();

        private float FecharQuadroNoValor(float ultimoValor)
        {
            float y = ultimoValor + RotuloAposLinha;
            LinhaHorizontal(y);
            return y;
        }

        private void LinhaHorizontal(float y)
        {
            if (_SoMedir) return;

            _Gfx.SetLineWidth(0.5F);
            _Gfx.DrawLine(new PointF(Esquerda, y), new PointF(Direita, y));
            _Gfx.Stroke();
        }

        /// <summary>
        /// Rótulo e valor de um campo que ocupa <paramref name="colunas"/> colunas a partir de <paramref name="coluna"/>.
        /// Como na DANFSe oficial, o valor que não cabe na largura continua nas linhas de baixo (até 3 linhas).
        /// Retorna a altura acrescentada pelas linhas a mais, para empurrar o restante do documento.
        /// </summary>
        private float Campo(int coluna, int colunas, float baseRotulo, String rotulo, String valor, Fonte fonteRotulo = null, float distanciaValor = ValorAposRotulo)
        {
            float largura = colunas * LarguraColuna - 2 * Recuo;
            Texto(rotulo, ColunaX(coluna), baseRotulo, fonteRotulo ?? _Rotulo, largura);

            float primeira = baseRotulo + distanciaValor;
            return Paragrafo(Valor(valor), ColunaX(coluna), primeira, largura, _Valor, LinhaTexto, 3) - primeira;
        }

        /// <summary>
        /// Rótulo e registros de uma lista, um por linha e sem quebra, para que as colunas do mesmo registro fiquem alinhadas.
        /// Além de <paramref name="maximo"/> registros, a linha seguinte traz "(...)" (NT 008, item 3.4.1, notas 5 e 6).
        /// Retorna a altura acrescentada pelas linhas a mais.
        /// </summary>
        private float Lista(int coluna, int colunas, float baseRotulo, String rotulo, IEnumerable<String> valores, int maximo)
        {
            float largura = colunas * LarguraColuna - 2 * Recuo;
            Texto(rotulo, ColunaX(coluna), baseRotulo, _Rotulo, largura);

            var todos = valores.ToList();
            var linhas = todos.Take(maximo).Select(v => DanfseViewModelCreator.Limitar(Valor(v), ReticenciasNomeEndereco)).ToList();
            if (todos.Count > maximo) linhas.Add("(...)");

            for (int i = 0; i < linhas.Count; i++)
                Texto(Encurtar(linhas[i], _Valor, largura), ColunaX(coluna), baseRotulo + ValorAposRotulo + i * LinhaLista, _Valor);

            return (linhas.Count - 1) * LinhaLista;
        }

        private static String Encurtar(String texto, Fonte fonte, float largura)
        {
            if (fonte.MedirLarguraTexto(texto) <= largura) return texto;
            while (texto.Length > 1 && fonte.MedirLarguraTexto(texto + "...") > largura)
                texto = texto.Substring(0, texto.Length - 1);
            return texto.TrimEnd() + "...";
        }

        private void Centralizado(String texto, float baseLinha, Fonte fonte)
        {
            float x = (Constantes.A4Largura - fonte.MedirLarguraTexto(texto)) / 2F;
            Texto(texto, x, baseLinha, fonte);
        }

        /// <summary>
        /// Escreve o texto com a linha de base em <paramref name="baseLinha"/>. Quando a largura é informada,
        /// reduz a fonte até 5 pt e, se ainda não couber, corta o texto.
        /// </summary>
        private void Texto(String texto, float x, float baseLinha, Fonte fonte, float largura = 0)
        {
            if (_SoMedir || String.IsNullOrEmpty(texto)) return;

            if (largura > 0 && fonte.MedirLarguraTexto(texto) > largura)
            {
                fonte = fonte.Clonar();
                while (fonte.Tamanho > 5F && fonte.MedirLarguraTexto(texto) > largura)
                    fonte.Tamanho -= 0.25F;

                texto = Encurtar(texto, fonte, largura);
            }

            _Gfx.ShowText(texto, new PointF(x, baseLinha - fonte.Ascendente), fonte);
        }

        /// <summary>
        /// Escreve um texto com quebra de linhas e retorna a linha de base da última linha escrita.
        /// </summary>
        private float Paragrafo(String texto, float x, float primeiraBase, float largura, Fonte fonte, float entreLinhas, int maximoLinhas)
        {
            if (String.IsNullOrWhiteSpace(texto)) return primeiraBase - entreLinhas;

            var linhas = new List<String>();
            foreach (var paragrafo in texto.Replace("\r", "").Split('\n'))
            {
                // Linha vazia ocupa espaço, como a primeira linha das informações complementares sem dados do contribuinte.
                if (paragrafo.Trim().Length == 0) { linhas.Add(String.Empty); continue; }

                var bloco = new TextBlock(paragrafo, fonte) { Width = largura };
                if (bloco.Height > 0) linhas.AddRange(bloco.Lines);
            }

            if (linhas.Count > maximoLinhas)
            {
                linhas = linhas.Take(maximoLinhas).ToList();
                linhas[maximoLinhas - 1] = linhas[maximoLinhas - 1].TrimEnd() + "...";
            }

            float y = primeiraBase;
            for (int i = 0; i < linhas.Count; i++)
            {
                y = primeiraBase + i * entreLinhas;
                Texto(linhas[i], x, y, fonte, largura);
            }

            return y;
        }

        private static String Valor(String valor) => String.IsNullOrWhiteSpace(valor) ? "-" : valor.Trim();

        private static String Moeda(double? valor) => DanfseViewModelCreator.Moeda(valor);

        private static String Percentual(double? valor) => DanfseViewModelCreator.Percentual(valor);

        #endregion
    }
}
