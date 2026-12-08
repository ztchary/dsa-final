#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static void carve_from(char *maze, int cols_stride, int grid_size, int r, int c, int *visited) {
	visited[r * grid_size + c] = 1;

	int dirs[4][2] = {
		{-1, 0},
		{ 0, 1},
		{ 1, 0},
		{ 0,-1}
	};

	for (int i = 3; i > 0; i--) {
		int j = rand() % (i + 1);
		int tmp0 = dirs[i][0];
		int tmp1 = dirs[i][1];
		dirs[i][0] = dirs[j][0];
		dirs[i][1] = dirs[j][1];
		dirs[j][0] = tmp0;
		dirs[j][1] = tmp1;
	}

	int mr = r * 2 + 1;
	int mc = c * 2 + 1;
	maze[mr * cols_stride + mc] = ' ';

	for (int i = 0; i < 4; i++) {
		int nr = r + dirs[i][0];
		int nc = c + dirs[i][1];

		if (nr < 0 || nr >= grid_size || nc < 0 || nc >= grid_size) {
			continue;
		}
		if (visited[nr * grid_size + nc]) {
			continue;
		}

		int wall_r = mr + dirs[i][0];
		int wall_c = mc + dirs[i][1];
		maze[wall_r * cols_stride + wall_c] = ' ';

		carve_from(maze, cols_stride, grid_size, nr, nc, visited);
	}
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

	carve_from(maze, cols_stride, size, 0, 0, visited);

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
