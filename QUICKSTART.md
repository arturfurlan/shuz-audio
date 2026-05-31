# ⚡ Quick Start Guide

## Em 3 Passos:

### 1️⃣ Instalar .NET SDK 8.0
https://dotnet.microsoft.com/download/dotnet/8.0

### 2️⃣ Abrir PowerShell nesta pasta e executar:
```powershell
.\build.ps1
```

### 3️⃣ Usar o aplicativo!
- Ajuste o slider de boost (100% = volume normal)
- Clique em "ATIVAR BOOST"
- Divirta-se! 🎵

---

## Ou via comandos manuais:

```powershell
dotnet restore
dotnet build
dotnet run
```

---

## Atalhos Úteis:

**Compilar para distribuir:**
```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

**Executável estará em:**
```
bin\Release\net8.0-windows\win-x64\publish\VelocivoSoundBooster.exe
```

---

## ❓ Problemas?

Veja [INSTALLATION.md](INSTALLATION.md) para guia completo.
