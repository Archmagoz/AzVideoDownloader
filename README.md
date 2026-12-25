# Az Video Downloader

Um wrapper com interface gráfica para **yt-dlp**, desenvolvido em WPF para facilitar o download de vídeos e áudios sem a necessidade de usar linha de comando.

A ideia não é reinventar o processo de download, mas oferecer uma interface simples para ferramentas que já fazem esse trabalho muito bem.

## Requisitos

* Windows 10 ou superior
* Windows x64
* Conexão com a internet

Não é necessário instalar Python, FFmpeg, yt-dlp ou Deno separadamente ao utilizar a versão distribuída do aplicativo.

## Uso

1. Abra o **Az Video Downloader**.
2. Cole a URL do vídeo no campo superior (ou use o botão de colar).
3. Aguarde o carregamento das informações, da thumbnail e dos formatos disponíveis.
4. Selecione o formato de vídeo e/ou áudio desejado.
5. Escolha o perfil de saída. Desmarque **Incluir áudio no vídeo** para gerar vídeo sem som. Use **Somente áudio** para extrair a faixa de áudio selecionada.
6. Escolha a pasta de saída.
7. Clique em **Baixar** e acompanhe o progresso na barra inferior. Se necessário, clique em **Cancelar**.
8. Ao final, o arquivo processado estará salvo na pasta selecionada.

## Interface da versão 1.x

### Vídeo carregado

Após colar a URL, o aplicativo lista os formatos de vídeo e áudio disponíveis, exibe a thumbnail e mostra as informações do conteúdo antes de baixar.

![Az Video Downloader - vídeo carregado](Docs/video-loaded.jpeg)

### Download em andamento

Durante o download, a lista de formatos é bloqueada, o botão **Baixar** vira **Cancelar** e a barra de progresso na parte inferior acompanha o andamento em porcentagem.

![Az Video Downloader - download em andamento](Docs/downloading.jpeg)

## Saída na versão 2.0

A lista de fontes mostra dados do arquivo original. Em downloads completos, o FFmpeg copia as faixas compatíveis sem perda de qualidade e converte as incompatíveis conforme a tabela. Se a gravação com cópia falhar, tenta novamente com conversão completa. Para editar no Premiere, prefira fontes H.264 (avc1) e AAC (mp4a) em MP4. A compatibilidade com o contêiner não garante suporte no editor. Na conversão, áudio com perdas usa estéreo a 48 kHz e alvo de 192 kb/s. Vídeos convertidos para H.264 usam 4:2:0 de 8 bits com preenchimento de dimensões ímpares. Não há conversão específica para HDR.

Em **Configurações → Aceleração de hardware**, escolha Automática (padrão), CPU, NVIDIA NVENC ou AMD AMF. A opção vale para a codificação H.264 em MP4, MKV e MOV, inclusive em recortes. O modo automático tenta NVIDIA e depois AMD. Se o codificador escolhido falhar, o programa usa a CPU com os arquivos já baixados. A barra de progresso indica o codificador em uso. É preciso uma GPU compatível e o driver do fabricante. A opção não acelera o download, a cópia direta, o áudio ou o VP9 em WebM.

| Saída | Codecs de conversão | Capa | Legendas de texto |
| --- | --- | --- | --- |
| MP4 | H.264 + AAC | Sim | mov_text |
| MKV | H.264 + AAC | Sim | SubRip |
| MOV | H.264 + AAC | Não | mov_text |
| WebM | VP9 + Opus | Não | WebVTT |
| MP3, M4A, FLAC | MP3, AAC, FLAC | Sim | Não |
| Opus, OGG, WAV, AAC | Opus, Vorbis, PCM 16 bits, AAC bruto | Não | Não |

* **Incorporar capa** vem marcado desde a abertura do aplicativo. A opção fica indisponível se a fonte não tiver miniatura ou o formato não aceitar capa. Você pode desmarcar a opção.
* **Recortar após baixar** baixa as fontes completas e recodifica o intervalo em segundos. Reserve espaço para as fontes e a saída. Capas e legendas ficam desativadas nos recortes.
* **Incorporar metadados** grava apenas o título editável no arquivo. AAC bruto não aceita essa opção. A disponibilidade das legendas manuais depende da fonte.
* **Usar sessão do Firefox** é opcional. Ative apenas para fontes confiáveis. A troca recarrega os formatos.
* O FFprobe verifica a família do contêiner, os codecs e as faixas antes de salvar. Arquivos existentes são preservados. Clique no título para mudar o nome.

Consulte o [guia de contribuição e testes](CONTRIBUTING.md).

## Dependências

O aplicativo utiliza:

* [yt-dlp](https://github.com/yt-dlp/yt-dlp) — extração de informações e download dos conteúdos.
* [FFmpeg](https://ffmpeg.org/) — conversão, mesclagem de streams e processamento de mídia.
* [Deno](https://deno.com/) — runtime utilizado pelo yt-dlp para determinados desafios de JavaScript do YouTube.

As ferramentas necessárias são distribuídas junto com o aplicativo.

## Aviso

Use esta ferramenta apenas para baixar conteúdo que você tenha permissão ou direito de baixar.

O Az Video Downloader é apenas uma interface para ferramentas de terceiros e **não fornece nem hospeda conteúdo protegido por direitos autorais**.

O uso da aplicação é de responsabilidade do usuário.

## Créditos

Este projeto não seria possível sem os projetos que fazem o trabalho pesado:

* **[yt-dlp](https://github.com/yt-dlp/yt-dlp)** — projeto responsável pela extração e download.
* **[FFmpeg](https://ffmpeg.org/)** — projeto responsável pelo processamento e conversão de mídia.
* **[Deno](https://deno.com/)** — runtime utilizado pelo yt-dlp.

Se você utiliza este aplicativo com frequência, considere apoiar os projetos originais e seus mantenedores.

## Licença

Este projeto é distribuído sob os termos da licença definida no arquivo [`LICENSE`](LICENSE.txt).
