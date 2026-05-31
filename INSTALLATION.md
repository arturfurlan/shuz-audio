# 🚀 Guia de Instalação e Execução

## Pré-requisitos

### 1. Instalar .NET SDK 8.0

O projeto requer .NET 8.0 SDK instalado.

**Download:** https://dotnet.microsoft.com/download/dotnet/8.0

Ou use o instalador direto:
```
https://dotnet.microsoft.com/en-us/download/dotnet/thank-you/sdk-8.0.100-windows-x64-installer
```

**Verificar instalação:**
```powershell
dotnet --version
```

### 2. Compilar e Executar

#### Método 1: Via Terminal (Recomendado)

```powershell
# Navegar até a pasta do projeto
cd "e:\DEV\Velocivo Sound"

# Restaurar pacotes
dotnet restore

# Compilar
dotnet build

# Executar
dotnet run
```

#### Método 2: Visual Studio 2022

1. Abra `VelocivoSoundBooster.sln`
2. Pressione F5 para compilar e executar

#### Método 3: Build para Distribuição

```powershell
# Build standalone (não requer .NET instalado)
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true

# Build com .NET runtime (requer .NET instalado)
dotnet publish -c Release -r win-x64 --self-contained false
```

O executável estará em:
```
bin\Release\net8.0-windows\win-x64\publish\VelocivoSoundBooster.exe
```

## ⚡ Execução Rápida

Se você já tem .NET instalado:

```powershell
cd "e:\DEV\Velocivo Sound"
dotnet run
```

## 🐛 Troubleshooting

### "No .NET SDKs were found"
- Instale o .NET SDK 8.0 do link acima
- Reinicie o terminal após instalação

### "Could not load file or assembly NAudio"
```powershell
dotnet restore
dotnet clean
dotnet build
```

### Erro de permissões de áudio
- Execute como Administrador
- Verifique se o dispositivo de áudio está funcionando

### Janela abre e fecha imediatamente
- Execute via terminal para ver mensagens de erro:
```powershell
dotnet run
```

## 📋 Checklist de Instalação

- [ ] .NET SDK 8.0 instalado
- [ ] `dotnet --version` retorna 8.0.x
- [ ] Pacotes restaurados (`dotnet restore`)
- [ ] Projeto compilado sem erros (`dotnet build`)
- [ ] Dispositivo de áudio funcionando

## 🎯 Próximos Passos

Após instalação bem-sucedida:

1. Execute o aplicativo
2. Teste com áudio (YouTube, música local)
3. Ajuste o slider de boost
4. Ative/Desative para testar

## 💡 Dicas

- **Primeiro teste:** Use 150-200% de boost
- **Volume alto:** Reduza volume mestre primeiro
- **Performance:** Feche aplicativos de áudio desnecessários
- **Debug:** Use Visual Studio para melhor experiência de desenvolvimento
