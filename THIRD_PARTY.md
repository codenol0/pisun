# Сторонние компоненты

pisun сам не реализует VPN-протоколы. Он запускает две отдельные программы как дочерние процессы
и передаёт им конфигурацию. Они не входят в исходники репозитория: их скачивает `get-engines.cmd`,
а в архиве из Releases они лежат в папке `bin` вместе со своими лицензиями (`bin/licenses`).

| Компонент | Версия | Лицензия | Исходники |
|---|---|---|---|
| sing-box | 1.14.4 | GPL-3.0-or-later | https://github.com/SagerNet/sing-box |
| Xray-core | 26.11.9 | MPL-2.0 | https://github.com/XTLS/Xray-core |

Списки правил для режима «Российские сайты напрямую» по умолчанию берутся из
[SagerNet/sing-geoip](https://github.com/SagerNet/sing-geoip) и [SagerNet/sing-geosite](https://github.com/SagerNet/sing-geosite)
(или с вашего сервера, если на нём есть зеркало `/geo/`).
