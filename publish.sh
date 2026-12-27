dotnet publish Platforms/WebGL2 -c Release -o docs
mv docs/wwwroot temp
rm -rf docs/*
mv temp/* docs
touch docs/.nojekyll
rm -rf temp