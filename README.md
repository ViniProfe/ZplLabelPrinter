# 🖨️ ZPL Label Printer - Universal

Aplicativo desktop universal para Windows, focado na operação e impressão de etiquetas térmicas utilizando a linguagem **ZPL (Zebra Programming Language)**. Ideal para logística, provedores de internet e assistência técnica que precisam imprimir etiquetas de identificação (MAC Address, Serial, SSID, etc.) de forma rápida e padronizada.

## ✨ Funcionalidades

- **Gerenciamento de Templates:** Importe arquivos `.zpl`/`.txt` ou cole códigos ZPL desenhados previamente e salve-os como modelos reutilizáveis.
- **Campos Dinâmicos:** O sistema lê o template ZPL e detecta automaticamente variáveis no formato `{{CAMPO}}`, gerando um formulário para preenchimento.
- **Otimizado para Pistola (Scanner):** Suporte a leitura contínua. Ao pressionar `Enter` (ou `Tab` da pistola), o cursor avança automaticamente para o próximo campo. No último campo, o `Enter` dispara a impressão.
- **Atalhos de Teclado:** Pressione `F5` ou `Ctrl+P` para imprimir a etiqueta instantaneamente.
- **Duplo Modo de Operação:**
  - **Modo Operação:** Interface limpa e focada, onde o operador apenas seleciona o modelo e escaneia os dados.
  - **Modo Editor:** Área restrita (protegida por senha `4080`) para alterar o layout ZPL, evitando modificações acidentais.
- **Múltiplos Meios de Envio:**
  - **TCP/IP:** Envio direto via Socket para impressoras de rede (porta 9100).
  - **Spooler do Windows:** Envio via RAW para impressoras locais (USB) utilizando a API `winspool.drv` (P/Invoke).
- **Segurança:** Tratamento de caracteres especiais no ZPL e validação de campos obrigatórios.

## 🛠️ Tecnologias Utilizadas

- **Linguagem:** C#
- **Framework:** .NET Framework 4.8 (Compatível com Windows 7 SP1, 10 e 11)
- **Interface:** Windows Forms (WinForms)
- **Comunicação:** `System.Net.Sockets` (TCP) e `System.Runtime.InteropServices` (P/Invoke `winspool.drv`)
- **Persistência:** Arquivos JSON em `%AppData%` (sem necessidade de banco de dados).

## 📋 Pré-requisitos

- **Windows 7 SP1, 10 ou 11** (x86 ou x64).
- **.NET Framework 4.8** (Geralmente já incluso no Windows 10/11. No Windows 7, pode ser necessário instalar o runtime).
- **Visual Studio 2022** (para compilar o código-fonte).

## 🚀 Como Compilar

1. Clone o repositório:
   ```bash
   git clone https://github.com/seu-usuario/zpl-label-printer.git
   ```
2. Abra o arquivo `ZplLabelPrinter.sln` no Visual Studio.
3. Certifique-se de que a referência `System.Web.Extensions` está adicionada ao projeto (para leitura de JSON).
4. Altere a configuração de compilação no topo da tela de `Debug` para `Release`.
5. Vá em **Compilar (Build)** -> **Compilar Solução (Build Solution)**.
6. O executável final estará na pasta `bin\Release\ZplLabelPrinter.exe`.

## 💻 Como Usar

### 1. Configurando a Impressora
1. Abra o aplicativo e clique em **⚙ Config.**.
2. Escolha a forma de conexão:
   - **Rede (TCP/IP):** Insira o IP da impressora e a porta (padrão `9100`).
   - **Spooler do Windows:** Selecione a impressora na lista (recomendado usar o driver `"Generic / Text Only"` ou `"ZDesigner"`).
3. Clique em **Salvar**.

### 2. Criando um Template
1. Na tela principal, clique em **🔒 Editor**.
2. Digite a senha de acesso: `4080`.
3. Clique em **Novo**, defina um nome e cole o código ZPL.
   - Use chaves duplas para definir os campos variáveis. Exemplo:
   ```zpl
   ^XA^CI28^FO40,50^A0N,30,30^FDMAC: {{MAC}}^FS^XZ
   ```
4. Clique em **💾 Salvar** e feche o editor.

### 3. Operando (Imprimindo)
1. Na tela principal, selecione o template desejado no topo.
2. Os campos (MAC, Serial, etc.) aparecerão na tela.
3. Utilize a pistola de código de barras ou digite os valores.
4. Pressione `Enter` no último campo ou clique em **🖨 Imprimir (F5)**.

## 📁 Estrutura do Projeto

- `Models/` — Classes de dados (Template, Configurações, Placeholders).
- `Helpers/` — Utilitários (Sanitização de input, Encoding, JSON).
- `Services/` — Regras de negócio (Parser ZPL, Log, envio TCP e Spooler).
- `Forms/` — Telas do sistema (Main, Editor, Configurações).

## 📝 Logs e Armazenamento

O aplicativo não exige privilégios de administrador. Todos os templates, configurações e logs de erro são salvos de forma segura no perfil do usuário:

```text
%AppData%\ZplLabelPrinter\
```

## 🧪 Testes sem Impressora Física

Se você não tem uma impressora ZPL no momento, pode testar o envio:

1. Instale a impressora **"Generic / Text Only"** no Windows (porta `FILE:`).
2. No app, selecione o **Spooler do Windows** e escolha essa impressora.
3. Ao imprimir, salve o arquivo gerado (`.prn`).
4. Abra o site [Labelary ZPL Viewer](http://labelary.com/viewer.html) e cole o conteúdo do arquivo para visualizar a etiqueta.

## 📄 Licença

Este projeto está sob a licença MIT. Sinta-se livre para usar, modificar e distribuir.
