# Video Uploader

Start Docker Desktop and open a terminal in the repository root.

### First deployment

Initialize Swarm once. Use the node ID printed by the first command in the second:

```sh
docker swarm init
docker node update --label-add video_storage=true <NODE-ID>
```

On a fresh checkout, build the local images before deploying:

```sh
docker build -t video-upload-api:1.0 -f SystemIntergration-VideoUploader/Dockerfile .
docker build -t video-queue-publisher:1.0 -f VideoQueue.Publisher/Dockerfile .
```

Set `VIDEO_RABBIT_PASSWORD` in your terminal and ensure the API user can write to the `uploads` and `metadata` directories in the `video_video-storage` volume. Start the stack:

```sh
docker stack deploy --resolve-image never -c stack.yaml video
```

### Subsequent starts

Start Docker Desktop. Swarm resumes the deployed services automatically. Open [Swagger](http://localhost:8080/swagger).
