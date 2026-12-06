# Фотографии, шрифты и лицензии

Проект использует фотографии с [Wikimedia Commons](https://commons.wikimedia.org/) и локальные копии шрифтов Google Fonts. Код проекта распространяется по MIT, но **на изображения и шрифты это не распространяется** — у них свои лицензии, перечисленные ниже.

## Фотографии

Все снимки были кадрированы, уменьшены и подвергнуты цветокоррекции для единого визуального стиля сайта. Такие производные изображения распространяются на условиях той же лицензии, что и оригинал (в частности, CC BY-SA требует указывать автора и распространять производные работы под той же лицензией).

| Файл в проекте | Оригинал | Автор | Лицензия |
|---|---|---|---|
| `wwwroot/images/hero.jpg` | [Fog - Grossgschneit, Mittelhäusern.jpg](https://commons.wikimedia.org/wiki/File:Fog_-_Grossgschneit,_Mittelh%C3%A4usern.jpg) | Jan Remund | [CC BY 2.0](https://creativecommons.org/licenses/by/2.0/) |
| `wwwroot/images/story.jpg` | [Sihlwald fog sun 20200122.jpg](https://commons.wikimedia.org/wiki/File:Sihlwald_fog_sun_20200122.jpg) | Daniel Kraft | [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) |
| `wwwroot/images/quote.jpg` | [Dülmen, Umland -- 2014 -- 7056.jpg](https://commons.wikimedia.org/wiki/File:D%C3%BClmen,_Umland_--_2014_--_7056.jpg) | Dietmar Rabich | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) |
| `wwwroot/images/products/pine.jpg` | [Delleboersterheide, natuurgebied van het It Fryske Gea. 25-12-2019. (actm.) 10.jpg](https://commons.wikimedia.org/wiki/File:Delleboersterheide,_natuurgebied_van_het_It_Fryske_Gea._25-12-2019._(actm.)_10.jpg) | Agnes Monkelbaan | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) |
| `wwwroot/images/products/birch.jpg` | [Betula pendula Finland.jpg](https://commons.wikimedia.org/wiki/File:Betula_pendula_Finland.jpg) | Percita at Flickr | [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0/) |
| `wwwroot/images/products/spruce.jpg` | [Kuusk Keila-Paldiski rdt ääres.jpg](https://commons.wikimedia.org/wiki/File:Kuusk_Keila-Paldiski_rdt_%C3%A4%C3%A4res.jpg) | Ivar Leidus | [CC BY-SA 3.0 EE](https://creativecommons.org/licenses/by-sa/3.0/ee/) |
| `wwwroot/images/products/oak.jpg` | [Humenné - Manor park - Protected common oak tree (quercus robur) in the manor park, summer (June 2007) 01.jpg](https://commons.wikimedia.org/wiki/File:Humenn%C3%A9_-_Manor_park_-_Protected_common_oak_tree_(quercus_robur)_in_the_manor_park,_summer_(June_2007)_01.jpg) | ZemplinTemplar | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) |
| `wwwroot/images/products/larch.jpg` | [Larix sibirica (6132312936).jpg](https://commons.wikimedia.org/wiki/File:Larix_sibirica_(6132312936).jpg) | Pavel Kazachkov | [CC BY 2.0](https://creativecommons.org/licenses/by/2.0/) |
| `wwwroot/images/products/fir.jpg` | [Siberian Fir (Abies sibirica) with secondary trunk, Mt Shoria, Kemerovo Oblast, Russia.jpg](https://commons.wikimedia.org/wiki/File:Siberian_Fir_(Abies_sibirica)_with_secondary_trunk,_Mt_Shoria,_Kemerovo_Oblast,_Russia.jpg) | Helmmet | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |

Скриншоты в `docs/screenshots/` созданы для этого проекта и содержат те же фотографии; при их переиспользовании действуют лицензии фотографий.

## Шрифты

Оба шрифта распространяются по [SIL Open Font License 1.1](https://openfontlicense.org/) и лежат в `wwwroot/fonts` как WOFF2. Сайт не делает запросов к Google Fonts во время работы.

| Шрифт | Авторы | Источник |
|---|---|---|
| **Cormorant Garamond** | Christian Thalmann, Cormorant Project Authors | [Google Fonts](https://fonts.google.com/specimen/Cormorant+Garamond) |
| **Manrope** | Mikhail Sharanda, Manrope Project Authors | [Google Fonts](https://fonts.google.com/specimen/Manrope) |

## Иконки и графика

- Логотип, favicon, карта питомника и декоративные линии нарисованы в SVG специально для проекта.
- Иконки интерфейса — набор простых SVG-символов внутри `_Layout.cshtml`.
- Никакие сторонние UI-фреймворки (Bootstrap, jQuery) в финальной версии не используются: только собственный CSS и JavaScript.

## Что делать при переиспользовании

1. Сохраните таблицу авторства выше или ссылку на этот файл.
2. Для изображений с CC BY-SA производные работы распространяйте под CC BY-SA.
3. Не удаляйте уведомления об авторстве из репозитория.
