using DanfeSharp.Next.Esquemas.NFe;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace DanfeSharp.Next.Modelo
{
    /// <summary>
    /// Modelo de dados utilizado para o DANFE.
    /// </summary>
    public class DanfeViewModel
    {
        private int _QuantidadeCanhoto;

        /// <summary>
        /// Quantidade de canhotos a serem impressos.
        /// </summary>
        public int QuantidadeCanhotos {
            get => _QuantidadeCanhoto;
            set
            {
                if (value >= 0 && value <= 2)
                    _QuantidadeCanhoto = value;
                else
                    throw new ArgumentOutOfRangeException("A quantidade de canhotos deve de 0 a 2.");
            }
        }

        private float _Margem;

        /// <summary>
        /// Magens horizontais e verticais do DANFE.
        /// </summary>
        public float Margem
        {
            get => _Margem;
            set
            {
                if (value >= 2 && value <= 5)
                    _Margem = value;
                else
                    throw new ArgumentOutOfRangeException("A margem deve ser entre 2 e 5.");
            }
        }

        /// <summary>
        /// <para>Número do Documento Fiscal</para>
        /// <para>Tag nNF</para>
        /// </summary>
        public int NfNumero { get; set; }

        /// <summary>
        /// <para>Série do Documento Fiscal</para>
        /// <para>Tag serie</para>
        /// </summary>
        public int NfSerie { get; set; }

        public Orientacao Orientacao { get; set; }

        /// <summary>
        /// Chave de Acesso
        /// </summary>
        public String ChaveAcesso { get; set; }
                    

        /// <summary>
        /// <para>Descrição da Natureza da Operação</para>
        /// <para>Tag natOp</para>
        /// </summary>
        public String NaturezaOperacao { get; set; }

        /// <summary>
        /// <para>Informações Complementares de interesse do Contribuinte</para>
        /// <para>Tag infCpl</para>
        /// </summary>
        public String InformacoesComplementares { get; set; }

        /// <summary>
        /// <para>Informações adicionais de interesse do Fisco</para>
        /// <para>Tag infAdFisco</para>
        /// </summary>
        public String InformacoesAdicionaisFisco { get; set; }

        /// <summary>
        /// <para>Data e Hora de emissão do Documento Fiscal</para>
        /// <para>Tag dhEmi ou dEmi</para>
        /// </summary>
        public DateTime? DataHoraEmissao { get; set; }

        /// <summary>
        /// <para>Data de Saída ou da Entrada da Mercadoria/Produto</para>
        /// <para>Tag dSaiEnt e dhSaiEnt</para>
        /// </summary>
        public DateTime? DataSaidaEntrada { get; set; }

        /// <summary>
        /// <para>Hora de Saída ou da Entrada da Mercadoria/Produto</para>
        /// <para>Tag dSaiEnt e hSaiEnt</para>
        /// </summary>
        public TimeSpan? HoraSaidaEntrada { get; set; }

        /// <summary>
        /// Dados do Emitente
        /// </summary>
        public EmpresaViewModel Emitente { get; set; }

        /// <summary>
        /// Dados do Destinatário
        /// </summary>
        public EmpresaViewModel Destinatario { get; set; }
        
        /// <summary>
        /// <para>Tipo de Operação - 0-entrada / 1-saída</para>
        /// <para>Tag tpNF</para>
        /// </summary>
        public int TipoNF { get; set; }
        
        /// <summary>
        /// Tipo de emissão
        /// </summary>
        public FormaEmissao TipoEmissao { get; set; }

        /// <summary>
        /// Numero do protocolo com sua data e hora
        /// </summary>
        public String ProtocoloAutorizacao { get; set; }

        /// <summary>
        /// Faturas da Nota Fiscal
        /// </summary>
        public List<DuplicataViewModel> Duplicatas { get; set; }        

        /// <summary>
        /// Dados da Transportadora
        /// </summary>
        public TransportadoraViewModel Transportadora { get; set; }

        /// <summary>
        /// View Model do bloco Cálculo do Imposto
        /// </summary>
        public CalculoImpostoViewModel CalculoImposto { get; set; }

        /// <summary>
        /// Produtos da Nota Fiscal
        /// </summary>
        public List<ProdutoViewModel> Produtos { get; set; }

        /// <summary>
        /// View Model do Bloco Cálculo do Issqn
        /// </summary>
        public CalculoIssqnViewModel CalculoIssqn { get; set; }

        /// <summary>
        /// Tipo de Ambiente
        /// </summary>
        public int TipoAmbiente { get; set; }

        /// <summary>
        /// Código do status da resposta, cStat, do elemento infProt.
        /// </summary>
        public int? CodigoStatusReposta { get; set; }

        /// <summary>
        /// Descrição do status da resposta, xMotivo, do elemento infProt.
        /// </summary>
        public String DescricaoStatusReposta { get; set; }

        /// <summary>
        /// Informações de Notas Fiscais referenciadas que serão levadas no texto adicional.
        /// </summary>
        public List<String> NotasFiscaisReferenciadas { get; set; }

        #region Local Retirada e Entrega

        public LocalEntregaRetiradaViewModel LocalRetirada { get; set; }

        public LocalEntregaRetiradaViewModel LocalEntrega { get; set; }

        #endregion

        #region Informações adicionais de compra

        /// <summary>
        /// Tag xNEmp
        /// </summary>
        public String NotaEmpenho { get; set; }

        /// <summary>
        /// Tag xPed
        /// </summary>
        public String Pedido { get; set; }

        /// <summary>
        /// Tag xCont
        /// </summary>
        public String Contrato { get; set; }

        #endregion


        #region Opções de exibição

        /// <summary>
        /// Exibi os valores do ICMS Interestadual e Valor Total dos Impostos no bloco Cálculos do Imposto.
        /// </summary>
        public bool ExibirIcmsInterestadual { get; set; } = true;

        /// <summary>
        /// Exibi os valores do PIS e COFINS no bloco Cálculos do Imposto.
        /// </summary>
        public bool ExibirPisConfins { get; set; } = true;

        /// <summary>
        /// Exibi o bloco "Informações do local de entrega" quando o elemento "entrega" estiver disponível.
        /// </summary>
        public bool ExibirBlocoLocalEntrega { get; set; } = true;

        /// <summary>
        /// Exibi o bloco "Informações do local de retirada" quando o elemento "retirada" estiver disponível.
        /// </summary>
        public bool ExibirBlocoLocalRetirada { get; set; } = true;

        
        /// <summary>
        /// Exibe o Nome Fantasia, caso disponível, ao invés da Razão Social no quadro identificação do emitente.
        /// </summary>
        public bool PreferirEmitenteNomeFantasia { get; set; } = true;

        /// <summary>
        /// Usa o leiaute da Reforma Tributária (NT 2026.010): CRT no quadro do emitente, quadro "Total do IBS/CBS/IS" e
        /// tributos do IBS, CBS e IS na tabela de produtos. É o leiaute padrão para todas as notas, de qualquer data, com ou
        /// sem IBS, CBS e IS (nulo ou true). Defina false para gerar no leiaute anterior à NT.
        /// </summary>
        public bool? ExibirLeiauteReformaTributaria { get; set; } = null;

        /// <summary>
        /// Usa a fonte Arial, sem serifa, como nos modelos de referência da NT 2026.010. Padrão: false, Times New Roman,
        /// conforme o item 7.7 do Manual do DANFE (Times New Roman ou Courier New).
        /// </summary>
        public bool UsarFonteArial { get; set; } = false;

        /// <summary>
        /// <para>Texto do QR Code da NF-e (NT 2026.010 item 4.5)</para>
        /// <para>Tag qrCode - ZX02</para>
        /// </summary>
        public String QrCode { get; set; }

        /// <summary>
        /// Exibe o quadro do QR Code ao lado dos dados adicionais quando a nota possuir a tag qrCode.
        /// </summary>
        public bool ExibirQrCode { get; set; } = true;

        /// <summary>
        /// Indica se o quadro do QR Code será desenhado.
        /// </summary>
        public bool UsarQrCode => ExibirQrCode && !String.IsNullOrWhiteSpace(QrCode);

        /// <summary>
        /// Indica se o leiaute da Reforma Tributária (NT 2026.010) será usado: sempre, salvo
        /// <see cref="ExibirLeiauteReformaTributaria"/> = false.
        /// </summary>
        public bool UsarLeiauteReformaTributaria => ExibirLeiauteReformaTributaria ?? true;


        #endregion

        #region Contingencia

        public DateTime? ContingenciaDataHora { get; set; }

        public String ContingenciaJustificativa { get; set; }

        /// <summary>
        /// Contingência com DANFE em formulário de segurança (FS ou FS-DA), MOC 7.0 Anexo II, item 3.9.2.
        /// </summary>
        public bool IsContingenciaFormularioSeguranca => TipoEmissao == FormaEmissao.ContingenciaFS || TipoEmissao == FormaEmissao.ContingenciaFSDA;

        /// <summary>
        /// Contingência com prévio registro do EPEC, MOC 7.0 Anexo II, item 3.9.3.
        /// </summary>
        public bool IsContingenciaEpec => TipoEmissao == FormaEmissao.ContingenciaDPEC;

        /// <summary>
        /// Conteúdo de 36 dígitos do código de barras adicional "Dados da NF-e" (FS e FS-DA), MOC 7.0 Anexo II,
        /// item 3.9.2: cUF, tpEmis, CNPJ/CPF, vNF, ICMSp, ICMSs, DD e DV.
        /// </summary>
        public String DadosNFeContingencia { get; set; }

        /// <summary>
        /// Número, data e hora do protocolo de autorização do EPEC (MOC 7.0 Anexo II, item 3.9.3). Não vem no XML
        /// da NF-e: informe-o ou use <see cref="DanfeViewModelCreator.DefinirProtocoloEpec"/> com o XML do evento.
        /// </summary>
        public String ProtocoloEpec { get; set; }

        #endregion

        public DanfeViewModel ()
	    {
            QuantidadeCanhotos = 1;
            Margem = 4;
            Orientacao = Orientacao.Retrato;
            CalculoImposto = new CalculoImpostoViewModel();
            Emitente = new EmpresaViewModel();
            Destinatario = new EmpresaViewModel();
            Duplicatas = new List<DuplicataViewModel>();
            Produtos = new List<ProdutoViewModel>();
            Transportadora = new TransportadoraViewModel();
            CalculoIssqn = new CalculoIssqnViewModel();
            NotasFiscaisReferenciadas = new List<string>();
        }

        
        public Boolean MostrarCalculoIssqn { get; set; }
    
                
        /// <summary>
        /// Substitui o ponto e vírgula (;) por uma quebra de linha.
        /// </summary>
        private String BreakLines(String str)
        {
            return str == null ? String.Empty : str.Replace(';', '\n');
        }   
       
        public static DanfeViewModel CreateFromXmlFile(String path)
        {
            return DanfeViewModelCreator.CriarDeArquivoXml(path);
        }

        public static DanfeViewModel CreateFromXmlString(String xml)
        {
            return DanfeViewModelCreator.CreateFromXmlString(xml);
        }

        /// <summary>
        /// Número da nota como impresso no canhoto e no quadro do DANFE: "Nº 000.000.001" nos modelos da NT 2026.010.
        /// </summary>
        public String TextoNumeroNf => (UsarLeiauteReformaTributaria ? "Nº " : "Nº.: ") + NfNumero.ToString(Formatador.FormatoNumeroNF);

        /// <summary>
        /// Série da nota como impressa no canhoto e no quadro do DANFE: "SÉRIE 001" nos modelos da NT 2026.010.
        /// </summary>
        public String TextoSerieNf => UsarLeiauteReformaTributaria ? $"SÉRIE {NfSerie:000}" : $"Série: {NfSerie}";

        public virtual String TextoRecebimento
        {
            get
            {
                // Texto do canhoto nos modelos de referência da NT 2026.010.
                if (UsarLeiauteReformaTributaria)
                    return $"RECEBEMOS DE {Emitente.RazaoSocial?.ToUpperInvariant()} OS PRODUTOS/SERVIÇOS CONSTANTES DA NOTA FISCAL ELETRÔNICA INDICADA AO LADO";

                return $"Recebemos de {Emitente.RazaoSocial} os produtos e/ou serviços constantes na Nota Fiscal Eletrônica indicada {(Orientacao == Orientacao.Retrato ? "abaixo" : "ao lado" )}. Emissão: {DataHoraEmissao.Formatar()} Valor Total: R$ {CalculoImposto.ValorTotalNota.Formatar()} Destinatário: {Destinatario.RazaoSocial}";
            }
        }

        /// <summary>
        /// Conteúdo do quadro "Reservado ao Fisco". Fica vazio: o MOC 7.0 Anexo II, item 3.1.9, diz que o contribuinte
        /// não deve preenchê-lo. O aviso de contingência vai no início das informações complementares
        /// (<see cref="TextoContingencia"/>).
        /// </summary>
        public virtual String TextoAdicionalFisco() => String.Empty;

        /// <summary>
        /// Aviso da emissão em contingência, com data, hora e justificativa, impresso em destaque no início das
        /// informações complementares (MOC 7.0 Anexo II, capítulo 3). Vazio na emissão normal.
        /// </summary>
        public virtual String TextoContingencia()
        {
            StringBuilder sb = new StringBuilder();

            var nomeContingencia = TipoEmissao switch
            {
                FormaEmissao.ContingenciaSVCAN => "DANFE EM CONTINGÊNCIA SVC-AN",
                FormaEmissao.ContingenciaSVCRS => "DANFE EM CONTINGÊNCIA SVC-RS",
                FormaEmissao.ContingenciaSCAN => "DANFE EM CONTINGÊNCIA SCAN",
                FormaEmissao.ContingenciaFS => "DANFE EM CONTINGÊNCIA FS",
                FormaEmissao.ContingenciaFSDA => "DANFE EM CONTINGÊNCIA FS-DA",
                FormaEmissao.ContingenciaDPEC => "DANFE EM CONTINGÊNCIA EPEC",
                _ => null
            };

            if (nomeContingencia != null)
            {
                sb.Append(nomeContingencia);

                if(ContingenciaDataHora.HasValue)
                {
                    sb.Append($" - {ContingenciaDataHora.FormatarDataHora()}");
                }

                if (!String.IsNullOrWhiteSpace(ContingenciaJustificativa))
                {
                    sb.Append($" - {ContingenciaJustificativa}");
                }

                sb.Append(".");

            }

            return sb.ToString();
        }

        /// <summary>
        /// Um grupo de volumes em texto, com os rótulos do quadro do transportador e só os campos informados.
        /// </summary>
        private static String TextoVolume(VolumeViewModel v)
        {
            var partes = new List<String>();
            if (v.QuantidadeVolumes.HasValue) partes.Add("Quantidade " + v.QuantidadeVolumes.Formatar("0.###"));
            if (!String.IsNullOrWhiteSpace(v.Especie)) partes.Add("Espécie " + v.Especie);
            if (!String.IsNullOrWhiteSpace(v.Marca)) partes.Add("Marca " + v.Marca);
            if (!String.IsNullOrWhiteSpace(v.Numeracao)) partes.Add("Numeração " + v.Numeracao);
            if (v.PesoBruto.HasValue) partes.Add("Peso Bruto " + v.PesoBruto.Formatar("N3") + " kg");
            if (v.PesoLiquido.HasValue) partes.Add("Peso Líquido " + v.PesoLiquido.Formatar("N3") + " kg");
            return String.Join(", ", partes);
        }

        public virtual String TextoAdicional()
        {
            StringBuilder sb = new StringBuilder();

            // O aviso de contingência abre o campo, em destaque (MOC 7.0 Anexo II, capítulo 3).
            var contingencia = TextoContingencia();
            if (!String.IsNullOrEmpty(contingencia))
                sb.Append(contingencia).Append("\r\n");

            if (!String.IsNullOrEmpty(InformacoesComplementares))
                sb.AppendChaveValor("Inf. Contribuinte", InformacoesComplementares).Replace(";", "\r\n");

            if (!String.IsNullOrEmpty(Destinatario.Email))
            {
                // Adiciona um espaço após a virgula caso necessário, isso facilita a quebra de linha.
                var destEmail = Regex.Replace(Destinatario.Email, @"(?<=\S)([,;])(?=\S)", "$1 ").Trim(new char[] {' ', ',', ';'});
                sb.AppendChaveValor("Email do Destinatário", destEmail);
            }

            if (!String.IsNullOrEmpty(InformacoesAdicionaisFisco))
                sb.AppendChaveValor("Inf. fisco", InformacoesAdicionaisFisco);
            
            if (!String.IsNullOrEmpty(Pedido) && !Utils.StringContemChaveValor(InformacoesComplementares, "Pedido", Pedido))
                sb.AppendChaveValor("Pedido", Pedido);

            if (!String.IsNullOrEmpty(Contrato) && !Utils.StringContemChaveValor(InformacoesComplementares, "Contrato", Contrato))
                sb.AppendChaveValor("Contrato", Contrato);

            if (!String.IsNullOrEmpty(NotaEmpenho))
                sb.AppendChaveValor("Nota de Empenho", NotaEmpenho);


            foreach (var nfref in NotasFiscaisReferenciadas)
            {
                if (sb.Length > 0) sb.Append(" ");
                sb.Append(nfref);
            }

            // Grupos de volumes que passam das linhas do quadro do transportador, cada um como está no XML.
            var volumes = Transportadora?.VolumesNasInformacoesComplementares.ToList() ?? new List<VolumeViewModel>();
            int numeroVolume = TransportadoraViewModel.LinhasVolumesNoQuadro;
            foreach (var v in volumes)
            {
                numeroVolume++;
                if (sb.Length > 0) sb.Append("\r\n");
                sb.Append($"Volume {numeroVolume}: ").Append(TextoVolume(v));
            }


            #region Leiaute da Reforma Tributária (NT 2026.010)

            // Valores que não têm campo nos quadros de totais da NT 2026.010.
            if (UsarLeiauteReformaTributaria)
            {
                var c = CalculoImposto;
                var valores = new StringBuilder();

                if (ExibirPisConfins && c.ValorPis > 0) valores.AppendChaveValor("Valor do PIS", ((double?)c.ValorPis).FormatarMoeda());
                if (ExibirPisConfins && c.ValorCofins > 0) valores.AppendChaveValor("Valor da COFINS", ((double?)c.ValorCofins).FormatarMoeda());
                if (c.ValorII > 0) valores.AppendChaveValor("Valor do II", ((double?)c.ValorII).FormatarMoeda());
                if (ExibirIcmsInterestadual && c.vICMSUFRemet > 0) valores.AppendChaveValor("Valor do ICMS UF remetente", c.vICMSUFRemet.FormatarMoeda());

                if (valores.Length > 0)
                {
                    if (sb.Length > 0) sb.Append("\r\n");
                    sb.Append(valores);
                }
            }

            #endregion

            #region NT 2013.003 Lei da Transparência

            if (CalculoImposto.ValorAproximadoTributos.HasValue && (String.IsNullOrEmpty(InformacoesComplementares) ||
               !Regex.IsMatch(InformacoesComplementares, @"((valor|vlr?\.?)\s+(aprox\.?|aproximado)\s+(dos\s+)?(trib\.?|tributos))|((trib\.?|tributos)\s+(aprox\.?|aproximado))", RegexOptions.IgnoreCase)))
            {
                if (sb.Length > 0) sb.Append("\r\n");
                sb.Append("Valor Aproximado dos Tributos: ");
                sb.Append(CalculoImposto.ValorAproximadoTributos.FormatarMoeda());
            }

            #endregion


            return sb.ToString();
        }

        public Boolean IsRetrato => Orientacao == Orientacao.Retrato;
        public Boolean IsPaisagem => Orientacao == Orientacao.Paisagem;

    }
}
