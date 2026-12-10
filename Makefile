gen_mazes: gen_mazes.c
	gcc -o gen_mazes gen_mazes.c

mazes: gen_mazes
	mkdir -p mazes
	./gen_mazes 123 10 1000 
