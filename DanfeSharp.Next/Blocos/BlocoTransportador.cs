using DanfeSharp.Next.Modelo;
using System;

namespace DanfeSharp.Next.Blocos
{
    internal class BlocoTransportador : BlocoBase
    {
        public const float LarguraCampoPlacaVeiculo = 22F * Proporcao;
        public const float LarguraCampoCodigoAntt = 30F * Proporcao;
        public const float LarguraCampoCnpj = 31F * Proporcao;
        public const float LarguraCampoUf = 7F * Proporcao;
        public const float LarguraFrete = 34F * Proporcao;

        public BlocoTransportador(DanfeViewModel viewModel, Estilo campoEstilo) : base(viewModel, campoEstilo)
        {
            var transportadora = viewModel.Transportadora;

            // Rótulos e formatos dos modelos de referência da NT 2026.010 no leiaute da Reforma Tributária.
            bool rtc = viewModel.UsarLeiauteReformaTributaria;

            AdicionarLinhaCampos()
                .ComCampo(Strings.RazaoSocial, transportadora.RazaoSocial)
                .ComCampo(rtc ? "Frete por conta" : "Frete", rtc ? transportadora.ModalidadeFreteCurta : transportadora.ModalidadeFreteString, AlinhamentoHorizontal.Centro)
                .ComCampo("Código ANTT", transportadora.CodigoAntt, AlinhamentoHorizontal.Centro)
                .ComCampo("Placa do Veículo", transportadora.Placa, AlinhamentoHorizontal.Centro)
                .ComCampo(Strings.UF, transportadora.VeiculoUf, AlinhamentoHorizontal.Centro)
                .ComCampo(Strings.CnpjCpf, Formatador.FormatarCnpj(transportadora.CnpjCpf), AlinhamentoHorizontal.Centro)
                .ComLarguras(0, LarguraFrete, LarguraCampoCodigoAntt, LarguraCampoPlacaVeiculo, LarguraCampoUf, LarguraCampoCnpj);

            AdicionarLinhaCampos()
                .ComCampo(Strings.Endereco, transportadora.EnderecoLogadrouro)
                .ComCampo(Strings.Municipio, transportadora.Municipio)
                .ComCampo(Strings.UF, transportadora.EnderecoUf, AlinhamentoHorizontal.Centro)
                .ComCampo(Strings.InscricaoEstadual, transportadora.Ie, AlinhamentoHorizontal.Centro)
                .ComLarguras(0, LarguraCampoPlacaVeiculo + LarguraCampoCodigoAntt, LarguraCampoUf, LarguraCampoCnpj);

            AdicionarLinhaVolumes(new VolumeViewModel
            {
                QuantidadeVolumes = transportadora.QuantidadeVolumes,
                Especie = transportadora.Especie,
                Marca = transportadora.Marca,
                Numeracao = transportadora.Numeracao,
                PesoBruto = transportadora.PesoBruto,
                PesoLiquido = transportadora.PesoLiquido
            }, rtc, true);

            // Demais grupos vol, um por linha, só com os valores sob os rótulos da primeira linha. Cada grupo é
            // impresso como está no XML, sem somar nem resumir (NT 2026.010, item 4.4). Os que passam do limite vão
            // para as informações complementares (DanfeViewModel.TextoAdicional).
            foreach (var volume in transportadora.VolumesAdicionaisNoQuadro)
                AdicionarLinhaVolumes(volume, rtc, false);
        }

        private void AdicionarLinhaVolumes(VolumeViewModel v, bool rtc, bool comRotulos)
        {
            var l = (float)(LarguraCampoCodigoAntt + LarguraCampoPlacaVeiculo + LarguraCampoUf + LarguraCampoCnpj) / 3F;

            var linha = AdicionarLinhaCampos();
            String Rotulo(String r) => comRotulos ? r : null;

            if (!comRotulos)
                linha.Height = Constantes.CampoAltura - Estilo.FonteCampoCabecalho.AlturaLinha;

            if (rtc)
            {
                // A quantidade de volumes (qVol) é inteira; os pesos levam a unidade, como nos modelos.
                linha
                    .ComCampoNumerico(Rotulo(Strings.Quantidade), v.QuantidadeVolumes, 0)
                    .ComCampo(Rotulo("Espécie"), v.Especie)
                    .ComCampo(Rotulo("Marca"), v.Marca)
                    .ComCampo(Rotulo("Numeração"), v.Numeracao)
                    .ComCampo(Rotulo("Peso Bruto"), Peso(v.PesoBruto), AlinhamentoHorizontal.Direita)
                    .ComCampo(Rotulo("Peso Líquido"), Peso(v.PesoLiquido), AlinhamentoHorizontal.Direita);
            }
            else
            {
                linha
                    .ComCampoNumerico(Rotulo(Strings.Quantidade), v.QuantidadeVolumes, 3)
                    .ComCampo(Rotulo("Espécie"), v.Especie)
                    .ComCampo(Rotulo("Marca"), v.Marca)
                    .ComCampo(Rotulo("Numeração"), v.Numeracao)
                    .ComCampoNumerico(Rotulo("Peso Bruto"), v.PesoBruto, 3)
                    .ComCampoNumerico(Rotulo("Peso Líquido"), v.PesoLiquido, 3);
            }

            linha.ComLarguras(20F / 200F * 100, 0, 0, l, l, l);
        }

        internal static string Peso(double? kg) => kg.HasValue ? kg.Formatar("N3") + " kg" : null;

        public override PosicaoBloco Posicao => PosicaoBloco.Topo;
        public override string Cabecalho => "Transportador / Volumes Transportados";
    }
}
