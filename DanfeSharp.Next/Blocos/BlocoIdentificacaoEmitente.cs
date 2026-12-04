using System;
using System.Drawing;
using PdfSharp.Drawing;
using DanfeSharp.Next.Modelo;

namespace DanfeSharp.Next.Blocos
{
    internal class BlocoIdentificacaoEmitente : BlocoBase
    {
        public const float LarguraCampoChaveNFe = 93F;
        public const float AlturaLinha1 = 30;

        NumeroNfSerie2 ifdNfe;
        IdentificacaoEmitente idEmitente;

        public BlocoIdentificacaoEmitente(DanfeViewModel viewModel, Estilo estilo) : base(viewModel, estilo)
        {

            var textoConsulta = new TextoSimples(Estilo, Strings.TextoConsulta)
            {
                Height = 8,
                AlinhamentoHorizontal = AlinhamentoHorizontal.Centro,
                AlinhamentoVertical = AlinhamentoVertical.Centro,
                TamanhoFonte = 9,
                // Nos modelos da NT 2026.010 o texto de consulta fica em cinza.
                Cinza = estilo.CamposModeloNt2026010
            };

            var campoChaveAcesso = new Campo("Chave de Acesso", Formatador.FormatarChaveAcesso(ViewModel.ChaveAcesso), estilo, AlinhamentoHorizontal.Centro)
            {
                Height = Constantes.CampoAltura,
                // Nos modelos da NT 2026.010 a chave de acesso continua centralizada e em negrito.
                AlinhamentoFixo = true,
                NegritoFixo = true,
                LinhaUnica = true
            };
            var coluna3 = new VerticalStack();

            if (ViewModel.IsContingenciaFormularioSeguranca)
            {
                // MOC 7.0 Anexo II, item 3.9.2: no campo 1, o código de barras adicional "Dados da NF-e" no lugar do
                // texto de consulta. Os dois códigos ficam com barras de 8 mm, a altura mínima do item 2.
                float alturaCodigo = 8F + 2 * Barcode128C.MargemVertical;
                var codigoChave = new Barcode128C(viewModel.ChaveAcesso, Estilo) { Height = alturaCodigo };
                var codigoDados = new Barcode128C(viewModel.DadosNFeContingencia, Estilo) { Height = alturaCodigo };
                coluna3.Add(codigoChave, campoChaveAcesso, codigoDados);
            }
            else
            {
                var codigoBarras = new Barcode128C(viewModel.ChaveAcesso, Estilo) { Height = AlturaLinha1 - textoConsulta.Height - campoChaveAcesso.Height };
                coluna3.Add(codigoBarras, campoChaveAcesso, textoConsulta);
            }

            ifdNfe = new NumeroNfSerie2(estilo, ViewModel);
            idEmitente = new IdentificacaoEmitente(Estilo, ViewModel);

            FlexibleLine fl = new FlexibleLine() { Height = coluna3.Height }
            .ComElemento(idEmitente)
            .ComElemento(ifdNfe)
            .ComElemento(coluna3)
            .ComLarguras(0, 15, 46.5F);

            MainVerticalStack.Add(fl);

            // Rótulos dos modelos de referência da NT 2026.010 no leiaute da Reforma Tributária.
            bool rtc = ViewModel.UsarLeiauteReformaTributaria;

            // Campo 2 (MOC 7.0 Anexo II, item 3.1.2): protocolo de autorização de uso, dados da NF-e (FS e FS-DA,
            // item 3.9.2) ou protocolo do EPEC (item 3.9.3).
            String rotuloCampo2 = rtc ? "Protocolo de autorização de uso" : "Protocolo de autorização";
            String conteudoCampo2 = ViewModel.ProtocoloAutorizacao;

            if (ViewModel.IsContingenciaFormularioSeguranca)
            {
                rotuloCampo2 = "Dados da NF-e";
                conteudoCampo2 = Formatador.FormatarChaveAcesso(ViewModel.DadosNFeContingencia);
            }
            else if (ViewModel.IsContingenciaEpec && !String.IsNullOrWhiteSpace(ViewModel.ProtocoloEpec))
            {
                rotuloCampo2 = "Protocolo de autorização do EPEC";
                conteudoCampo2 = ViewModel.ProtocoloEpec;
            }

            // Nos modelos da NT 2026.010, o protocolo e o CNPJ do emitente ficam alinhados à direita.
            AdicionarLinhaCampos()
                .ComCampo("Natureza da operação", ViewModel.NaturezaOperacao)
                .ComCampoAlinhamentoFixo(rotuloCampo2, conteudoCampo2, rtc ? AlinhamentoHorizontal.Direita : AlinhamentoHorizontal.Centro)
                .ComLarguras(0, 46.5F);

            AdicionarLinhaCampos()
                .ComCampo("Inscrição Estadual", ViewModel.Emitente.Ie, AlinhamentoHorizontal.Centro)
                .ComCampo(rtc ? "Inscrição Estadual do Substituto Tributário" : "Inscrição Estadual do Subst. Tributário", ViewModel.Emitente.IeSt, AlinhamentoHorizontal.Centro)
                .ComCampoAlinhamentoFixo(rtc ? "CNPJ / CPF" : "Cnpj", Formatador.FormatarCpfCnpj(ViewModel.Emitente.CnpjCpf), rtc ? AlinhamentoHorizontal.Direita : AlinhamentoHorizontal.Centro)
                .ComLargurasIguais();

            if (ViewModel.UsarLeiauteReformaTributaria)
            {
                // NT 2026.010 item 4.2: CRT e área reservada ao Tipo de Regime de Apuração do IBS e da CBS,
                // que fica em branco enquanto não houver tag publicada.
                AdicionarLinhaCampos()
                    .ComCampo("Código do Regime Tributário", ViewModel.Emitente.CrtDescricao, AlinhamentoHorizontal.Centro)
                    .ComCampo("Tipo de Regime de Apuração do IBS e da CBS", null, AlinhamentoHorizontal.Centro)
                    .ComLarguras(50F, 0);
            }

        }

        public XImage Logo
        {
            get => idEmitente.Logo;
            set => idEmitente.Logo = value;
        }

        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
        public override bool VisivelSomentePrimeiraPagina => false;

        public RectangleF RetanguloNumeroFolhas => ifdNfe.RetanguloNumeroFolhas;
    }
}
