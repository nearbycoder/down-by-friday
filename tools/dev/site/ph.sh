set -e; P=scratch/site/ph; M=site/media
for t in 0 1 2 3 4; do magick $P/town-$t.png -resize 960x600^ -gravity center -extent 960x600 -quality 80 $M/town-$t.jpg; done
magick $P/town-5.png -resize 1280x720 -quality 80 $M/yard.jpg; magick $P/hero.png -quality 80 $M/hero.jpg; cp $M/hero.jpg $M/trailer.jpg
magick $P/off.png -resize 1280x720 -quality 78 $P/off.jpg; magick $P/hero.png -resize 1280x720 -quality 78 $P/on.jpg
for n in 1 2 3 4 5 6 7 8 9 10 11 12; do cp $P/off.jpg $M/lab-$n-off.jpg; cp $P/on.jpg $M/lab-$n-on.jpg; done
ffmpeg -v error -y -stream_loop 2 -framerate 24 -i $P/f/%03d.jpg -vf scale=1280:-2 -threads 3 -c:v libx264 -crf 30 -pix_fmt yuv420p -movflags +faststart -an $M/hero.mp4; ffmpeg -v error -y -stream_loop 5 -framerate 24 -i $P/f/%03d.jpg -f lavfi -i anullsrc -shortest -vf scale=1280:-2 -threads 3 -c:v libx264 -crf 32 -pix_fmt yuv420p -movflags +faststart -c:a aac $M/trailer.mp4
magick $P/hero.png -resize 1200x630^ -gravity center -extent 1200x630 -quality 82 $M/share.jpg
