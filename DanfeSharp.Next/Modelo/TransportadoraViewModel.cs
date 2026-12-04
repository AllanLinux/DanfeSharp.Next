using System;
using System.Collections.Generic;
using System.Linq;

namespace DanfeSharp.Next.Modelo
{
    public class TransportadoraViewModel : EmpresaViewModel
    {
        public static readonly Dictionary<int, String> ModalidadesFrete = new Dictionary<int,string>()
        {
            {0, "Por conta Remetente"},
            {1, "Por conta Destinatário"},
            {2, "Por conta Terceiros"},
            {3, "Próprio, por conta Rem."},
            {4, "Próprio, por conta Dest."},
            {9, "Sem Transporte"}
        };

        /// <summary>
        /// <para>Modalidade do frete.</para>
        /// <para>Tag modFrete</para>
        /// </summary>
        public int ModalidadeFrete { get; set; }
        
        /// <summary>
        /// <para>Registro Nacional de Transportador de Carga (ANTT).</para>
        /// <para>Tag RNTC</para>
        /// </summary>
        public String CodigoAntt { get; set; }

        /// <summary>
        /// <para>Placa do Veículo.</para>
        /// <para>Tag placa</para>
        /// </summary>
        public String Placa { get; set; }

        /// <summary>
        /// <para>Sigla da UF do Veículo</para>
        /// <para>Tag UF</para>
        /// </summary>
        public String VeiculoUf { get; set; }

        /// <summary>
        /// <para>Quantidade de volumes transportados.</para>
        /// <para>Tag qVol</para>
        /// </summary>
        public Double? QuantidadeVolumes { get; set; }

        /// <summary>
        /// <para>Espécie dos volumes transportados.</para>
        /// <para>Tag esp</para>
        /// </summary>
        public String Especie { get; set; }

        /// <summary>
        /// <para>Marca dos volumes transportados.</para>
        /// <para>Tag marca</para>
        /// </summary>
        public String Marca { get; set; }

        /// <summary>
        /// <para>Numeração dos volumes transportados.</para>
        /// <para>Tag nVol</para>
        /// </summary>
        public String Numeracao { get; set; }

        /// <summary>
        /// <para>Peso Líquido (em kg).</para>
        /// <para>Tag pesoL</para>
        /// </summary>
        public Double? PesoLiquido { get; set; }

        /// <summary>
        /// <para>Peso Bruto (em kg).</para>
        /// <para>Tag pesoB</para>
        /// </summary>
        public Double? PesoBruto { get; set; }

        /// <summary>
        /// Quantidade de grupos de volumes (o primeiro e os adicionais) mostrados em linhas no quadro do transportador.
        /// Os demais vão para as informações complementares, para o quadro não crescer sem limite.
        /// </summary>
        public const int LinhasVolumesNoQuadro = 5;

        /// <summary>
        /// Grupos de volumes (tag vol) depois do primeiro, que fica em <see cref="QuantidadeVolumes"/>,
        /// <see cref="Especie"/>, <see cref="Marca"/>, <see cref="Numeracao"/>, <see cref="PesoBruto"/> e
        /// <see cref="PesoLiquido"/>. Cada um é impresso como está no XML, sem somar nem resumir (NT 2026.010, item 4.4).
        /// </summary>
        public List<VolumeViewModel> VolumesAdicionais { get; set; } = new List<VolumeViewModel>();

        /// <summary>
        /// Volumes adicionais mostrados em linhas no quadro do transportador.
        /// </summary>
        public IEnumerable<VolumeViewModel> VolumesAdicionaisNoQuadro =>
            (VolumesAdicionais ?? new List<VolumeViewModel>()).Take(LinhasVolumesNoQuadro - 1);

        /// <summary>
        /// Volumes que não cabem no quadro do transportador e vão para as informações complementares.
        /// </summary>
        public IEnumerable<VolumeViewModel> VolumesNasInformacoesComplementares =>
            (VolumesAdicionais ?? new List<VolumeViewModel>()).Skip(LinhasVolumesNoQuadro - 1);

        /// <summary>
        /// Verdadeiro quando há dados de transporte ou volumes a apresentar. Com frete 9 (sem ocorrência de transporte)
        /// e nenhum outro dado, é falso (NT 2026.010 item 4.4).
        /// </summary>
        public bool PossuiDadosTransporte
        {
            get
            {
                bool Texto(String s) => !String.IsNullOrWhiteSpace(s);

                return ModalidadeFrete != 9
                    || Texto(RazaoSocial) || Texto(CnpjCpf) || Texto(Ie) || Texto(EnderecoLogadrouro) || Texto(Municipio)
                    || Texto(CodigoAntt) || Texto(Placa) || Texto(Especie) || Texto(Marca) || Texto(Numeracao)
                    || QuantidadeVolumes > 0 || PesoBruto > 0 || PesoLiquido > 0
                    || (VolumesAdicionais != null && VolumesAdicionais.Any(v => v.PossuiDados));
            }
        }

        /// <summary>
        /// Modalidade do frete no formato dos modelos da NT 2026.010, campo "Frete por conta": "0 - Remetente".
        /// </summary>
        public String ModalidadeFreteCurta
        {
            get
            {
                switch (ModalidadeFrete)
                {
                    case 0: return "0 - Remetente";
                    case 1: return "1 - Destinatário";
                    case 2: return "2 - Terceiros";
                    case 3: return "3 - Próprio, por conta do Remetente";
                    case 4: return "4 - Próprio, por conta do Destinatário";
                    case 9: return "9 - Sem Ocorrência de Transporte";
                    default: return $"({ModalidadeFrete})";
                }
            }
        }

        public String ModalidadeFreteString
        {
            get
            {
                String result = "";

                if (ModalidadesFrete.ContainsKey(ModalidadeFrete))
                {
                    result = $"{ModalidadeFrete}-{ModalidadesFrete[ModalidadeFrete]}";
                }
                else
                {
                    result = $"({ModalidadeFrete})";
                }

                return result;
            }
        }
    }
}
