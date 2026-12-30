@echo off
echo Gerando a Janelinha pronta para usar, sem precisar de SDK...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publicar
echo.
echo Pronto! O programa esta na pasta publicar\Janelinha.exe
pause
