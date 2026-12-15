@echo off
chcp 65001 > nul
:: 65001 - UTF-8
:: ALT3: Fake TTL + Multidisorder (good for MTS / Megafon / Beeline / mobile ISPs)

cd /d "%~dp0.."
call service.bat status_zapret
call service.bat check_updates
call service.bat load_game_filter
call service.bat load_youtube_ws
call service.bat load_user_lists
echo:

set "BIN=%~dp0..\bin\"
set "LISTS=%~dp0..\lists\"
set "LUA=%~dp0..\lua\"
cd /d "%BIN%"

start "zapret: %~n0" /min "%BIN%winws2.exe" --wf-l3=ipv4 --wf-raw-filter="(ip.SrcAddr < 172.16.0.2 or ip.SrcAddr > 172.16.0.2) and (ip.DstAddr < 172.16.0.2 or ip.DstAddr > 172.16.0.2) and (packet[12] < 26 or packet[12] > 26) and (packet[16] < 26 or packet[16] > 26) and outbound and (not tcp or tcp.PayloadLength > 0)" --wf-tcp-out=80,443,2053,2083,2087,2096,8443,%GameFilterTCP% --wf-udp-out=443,19294-19344,50000-50100,%GameFilterUDP% %YoutubeWSOptions% ^
--blob=zero4:0x00000000 ^
--lua-init=@"%LUA%blobs.lua" ^
--lua-init=@"%LUA%zapret-lib.lua" ^
--lua-init=@"%LUA%zapret-antidpi.lua" ^
--template=i ^
--ipset-exclude="%LISTS%ipset-exclude.txt" --ipset-exclude="%LISTS%ipset-exclude-user.txt" ^
--new ^
--template=h ^
--hostlist-exclude="%LISTS%list-exclude.txt" --hostlist-exclude="%LISTS%list-exclude-user.txt" ^
--import=i ^
--new ^
%YoutubeWSProfile% ^
--name="Googlevideo Quic Drop" ^
--filter-udp=443 ^
--hostlist-domains=googlevideo.com,c.youtube.com,gvt1.com ^
--import=i ^
--payload=quic_initial ^
--lua-desync=drop ^
--new ^
--name="Domain Quic Drop" ^
--filter-udp=443 ^
--hostlist="%LISTS%list-general.txt" --hostlist="%LISTS%list-general-user.txt" --hostlist="%LISTS%list-google.txt" ^
--import=h ^
--payload=quic_initial ^
--lua-desync=drop ^
--new ^
--name="Discord Voice" ^
--filter-udp=19294-19344,50000-50100 ^
--import=i ^
--out-range=-n10 ^
--payload=all ^
--lua-desync=fake:blob=quic_google2:ip_ttl=6:repeats=6:payload=all ^
--lua-desync=fake:blob=ACTIVE_DISCORD:ip_ttl=6:repeats=3:payload=all ^
--new ^
--name="Discord Media" ^
--filter-tcp=2053,2083,2087,2096,8443 ^
--hostlist-domains=discord.media ^
--import=i ^
--payload=tls_client_hello ^
--lua-desync=fake:blob=tls_google:ip_ttl=6:repeats=4 ^
--lua-desync=multidisorder:pos=1,midsld:ip_id=zero ^
--new ^
--name="Googlevideo" ^
--filter-tcp=443 ^
--hostlist-domains=googlevideo.com,c.youtube.com,gvt1.com ^
--import=i ^
--payload=tls_client_hello ^
--lua-desync=fake:blob=tls_google:ip_ttl=3:repeats=6 ^
--lua-desync=multidisorder:pos=1,midsld:ip_id=zero ^
--new ^
--name="Youtube" ^
--filter-tcp=443 ^
--hostlist="%LISTS%list-google.txt" ^
--import=i ^
--payload=tls_client_hello ^
--lua-desync=fake:blob=tls_google:ip_ttl=6:repeats=6 ^
--lua-desync=multidisorder:pos=1,midsld:ip_id=zero ^
--new ^
--name="Domain TLS" ^
--filter-tcp=80,443 ^
--hostlist="%LISTS%list-general.txt" --hostlist="%LISTS%list-general-user.txt" ^
--import=h ^
--payload=tls_client_hello ^
--lua-desync=fake:blob=tls_google:ip_ttl=6:repeats=6 ^
--lua-desync=multidisorder:pos=1,midsld:ip_id=zero ^
--payload=http_req ^
--lua-desync=multisplit:pos=method+2 ^
--new ^
--name="IP Quic Drop" ^
--filter-udp=443 ^
--ipset="%LISTS%ipset-all.txt" ^
--import=h ^
--payload=quic_initial ^
--lua-desync=drop ^
--new ^
--name="IP TLS" ^
--filter-tcp=80,443,8443 ^
--ipset="%LISTS%ipset-all.txt" ^
--import=h ^
--payload=tls_client_hello ^
--lua-desync=fake:blob=tls_google:ip_ttl=6:repeats=6 ^
--lua-desync=multidisorder:pos=1,midsld:ip_id=zero ^
--payload=http_req ^
--lua-desync=multisplit:pos=method+2 ^
--new ^
--name="GameFilter TCP" ^
--filter-tcp=%GameFilterTCP% ^
--ipset="%LISTS%ipset-all.txt" ^
--import=i ^
--out-range=-n3 ^
--payload=all ^
--lua-desync=multisplit:pos=1:seqovl=568:seqovl_pattern=tls_4pda:payload=all ^
--new ^
--name="GameFilter UDP" ^
--filter-udp=%GameFilterUDP% ^
--ipset="%LISTS%ipset-all.txt" ^
--import=i ^
--out-range=-n2 ^
--payload=all ^
--lua-desync=fake:blob=ACTIVE_GAME:repeats=12:payload=all
