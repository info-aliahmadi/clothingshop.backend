
Run the all containers :

docker-compose up -d
http://localhost:9200
http://localhost:5601

Test the redis container :


Add-Migration UpdateSearchTermDomain -Context ApplicationDbContext -StartupProject Hydra.Web

Update-Database -Context ApplicationDbContext -verbose -StartupProject Hydra.Web


Remove-Migration -Context ApplicationDbContext -StartupProject Hydra.Web




===============================================================================

Update-Database 20261105161707_UpdateSearchTermDomain -Context ApplicationDbContext -verbose

Remove-Migration -Context ApplicationDbContext -StartupProject Hydra.Web


-- remove migration
Update-Database -Migration 0 -Context ApplicationDbContext  -StartupProject Hydra.Web
Remove-Migration -Context ApplicationDbContext -StartupProject Hydra.Web


