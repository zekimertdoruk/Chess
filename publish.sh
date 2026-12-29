rm -rf Platforms/WebGL2/bin Platforms/WebGL2/obj docs
dotnet publish Platforms/WebGL2 -c Release -o publish_tmp
mv publish_tmp/wwwroot docs
rm -rf publish_tmp
touch docs/.nojekyll
git add .
git commit -m "$1"