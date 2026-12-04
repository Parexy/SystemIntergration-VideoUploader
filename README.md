# Video Uploader

Start Docker Desktop with Linux containers and open a terminal in the repository root.

## First deployment

Initialize Swarm once. Use the node ID printed by the first command in the second.

```sh
docker swarm init
docker node update --label-add video_storage=true <NODE-ID>
```

Build the three application images and start the stack:

```sh
docker build -t video-upload-api:1.1 -f SystemIntergration-VideoUploader/Dockerfile .
docker build -t video-queue-publisher:1.0 -f VideoQueue.Publisher/Dockerfile .
docker build -t video-worker:1.0 VideoProcessing.Worker
docker stack deploy --resolve-image never -c stack.yaml video
```

Open [Swagger](http://localhost:8080/swagger) to upload a video. The default login for [RabbitMQ Management](http://localhost:15672) is `video` / `admin`. An existing RabbitMQ volume keeps its original password.

## Subsequent starts

Start Docker Desktop. Swarm resumes the deployed services automatically.
