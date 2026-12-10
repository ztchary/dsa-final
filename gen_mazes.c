#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static int carve_from(char *maze, int cols_stride, int grid_size, int start_r, int start_c, int *visited) {
	int total = grid_size * grid_size;
	int *stack_r = malloc((size_t)total * sizeof(int));
	int *stack_c = malloc((size_t)total * sizeof(int));
	if (!stack_r || !stack_c) {
		free(stack_r);
		free(stack_c);
		return 0;
	}

	int top = 0;
	stack_r[top] = start_r;
	stack_c[top] = start_c;
	visited[start_r * grid_size + start_c] = 1;
	maze[(start_r * 2 + 1) * cols_stride + (start_c * 2 + 1)] = ' ';

	static const int dirs[4][2] = {
		{-1, 0},
		{ 0, 1},
		{ 1, 0},
		{ 0,-1}
	};

	while (top >= 0) {
		int r = stack_r[top];
		int c = stack_c[top];

		int neighbors[4][2];
		int count = 0;
		for (int i = 0; i < 4; i++) {
			int nr = r + dirs[i][0];
			int nc = c + dirs[i][1];
			if (nr < 0 || nr >= grid_size || nc < 0 || nc >= grid_size) {
				continue;
			}
			if (visited[nr * grid_size + nc]) {
				continue;
			}
			neighbors[count][0] = nr;
			neighbors[count][1] = nc;
			count++;
		}

		if (count == 0) {
			top--;
			continue;
		}

		int pick = rand() % count;
		int nr = neighbors[pick][0];
		int nc = neighbors[pick][1];

		int mr = r * 2 + 1;
		int mc = c * 2 + 1;
		int wall_r = mr + (nr - r);
		int wall_c = mc + (nc - c);
		maze[wall_r * cols_stride + wall_c] = ' ';
		maze[(nr * 2 + 1) * cols_stride + (nc * 2 + 1)] = ' ';

		visited[nr * grid_size + nc] = 1;
		top++;
		stack_r[top] = nr;
		stack_c[top] = nc;
	}

	free(stack_r);
	free(stack_c);
	return 1;
}

char *gen_maze(int size) {
	int rows = size * 2 + 1;
	int cols = size * 2 + 1;
	int cols_stride = cols + 1;
	int total = rows * cols_stride;

	char *maze = malloc((size_t)total);
	if (!maze) {
		return NULL;
	}

	memset(maze, '#', (size_t)total);
	for (int r = 0; r < rows; r++) {
		maze[r * cols_stride + cols] = '\n';
	}

	int *visited = calloc((size_t)(size * size), sizeof(int));
	if (!visited) {
		free(maze);
		return NULL;
	}

	if (!carve_from(maze, cols_stride, size, 0, 0, visited)) {
		free(visited);
		free(maze);
		return NULL;
	}

	maze[1 * cols_stride + 1] = 'S';
	maze[(rows - 2) * cols_stride + (cols - 2)] = 'G';

	free(visited);
	return maze;
}

int main(int argc, char **argv) {
	if (argc != 4) {
		fprintf(stderr, "Usage: gen_mazes <seed> <count> <size>\n");
		return 1;
	}

	unsigned int seed = (unsigned int)atoi(argv[1]);
	int count = atoi(argv[2]);
	int size  = atoi(argv[3]);

	if (count <= 0 || size <= 0) {
		fprintf(stderr, "count and size must be positive integers\n");
		return 1;
	}

	srand(seed);

	for (int i = 0; i < count; i++) {
		char *maze = gen_maze(size);
		if (!maze) {
			fprintf(stderr, "Failed to allocate maze %d\n", i);
			return 1;
		}

		char path[256];
		snprintf(path, sizeof(path), "mazes/maze_%05d.txt", i);

		FILE *fp = fopen(path, "w");
		if (!fp) {
			perror(path);
			free(maze);
			return 1;
		}

		int total = (size * 2 + 2) * (size * 2 + 1);
		fwrite(maze, 1, (size_t)total, fp);
		fclose(fp);
		free(maze);
	}

	return 0;
}
