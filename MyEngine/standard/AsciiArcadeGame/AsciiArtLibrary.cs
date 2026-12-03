namespace ConsoleEngine;

/// <summary>
/// 스케일이 큰 멀티라인 ASCII 아트를 Shape 객체로 제공하는 라이브러리.
/// 콘솔 화면(120x38)에 맞춰 대형 배너, 플레이어 전함, 중형 구축함, 대형 드레드노트 보스,
/// 소행성/방어 포탑, 폭발 이펙트를 정의한다.
/// </summary>
public static class AsciiArtLibrary
{
    public static Shape CreateTitleBanner()
    {
        const string art = @"
  .---.  .-----.  .---.  .------.  .------.  .-----.  .------.  .-----.  .------.  .------.
 / ____| |__   __| /     \ |   __ \ |  ____| /  ___  \ |   __ \ |  ____| |  ____| |  ____|
| (___      | |   |  ( )  ||  |__) || |__    | |   |_| |  |__) || |  ___ | |__    | |__
 \___ \     | |   |   _   ||  _  /  |  __|   | |  ___  |  _  /  | | |_  ||  __|   |  __|
 ____) |    | |   |  / \  || | \ \  | |      | | |   | | | \ \  | |___) || |____  | |____
|_____/     |_|   |_/   \_||_|  \_\ |_|       \ \___/ / |_|  \_\  \_____/ |______| |______|
                                               \_____/   A S C I I   S I E G E   E D I T I O N";
        return new Shape(art, ' ');
    }

    public static Shape CreatePlayerShip()
    {
        // 가로 23, 세로 7 규모의 대형 전투함
        const string art = @"
           /\
          /  \
         / || \
    ____/  ||  \____
   /  ===  ||  ===  \
  <==[ (O) || (O) ]==>
   \__===__||__===__/
       /  /  \  \
      /__/    \__\";
        return new Shape(art, ' ');
    }

    public static Shape CreateCorvetteEnemy()
    {
        // 가로 15, 세로 5 규모의 적 공격함
        const string art = @"
     \  _  /
    .-'~~~'-.
   / (o) (o) \
  ===[=====]===>
      /   \
     /     \";
        return new Shape(art, ' ');
    }

    public static Shape CreateHeavyCruiserEnemy()
    {
        // 가로 21, 세로 6 규모의 중형 순양함
        const string art = @"
       .-----------.
     .'  [M]   [M]  '.
    /  ===  ===  ===  \
   <===(X)=========(X)===>
    \   |  |   |  |   /
     '--'--'---'--'--'";
        return new Shape(art, ' ');
    }

    public static Shape CreateDreadnoughtBoss()
    {
        // 가로 35, 세로 9 규모의 대형 드레드노트 보스
        const string art = @"
           .-------------------.
         .'  /""\    /""\    /""\  '.
        /   | () |  | () |  | () |   \
   .---'===='===='=='===='=='===='===='---.
  /  [CORE-01]  ===  [SHIELD]  ===  [CORE-02]  \
 <====(==)======(====)======(====)======(==)====>
  \  \____/  \____/  \____/  \____/  \____/  /
   '---.    .------------------------.    .---'
        \__/                          \__/";
        return new Shape(art, ' ');
    }

    public static Shape CreateAsteroidLarge()
    {
        // 가로 15, 세로 7 규모의 대형 소행성
        const string art = @"
      .-------.
    .'  / \  * '.
   /  .'   '.    \
  |  (  (@)  )    |
   \  '.   .'  # /
    '.  \_/   .'
      '-------'";
        return new Shape(art, ' ');
    }

    public static Shape CreateEnergyPod()
    {
        // 가로 9, 세로 4 규모의 회복/파워업 캡슐
        const string art = @"
   .---.
  / [+P] \
  \ [HP] /
   '---'";
        return new Shape(art, ' ');
    }

    public static Shape CreateExplosionBurst()
    {
        // 가로 17, 세로 7 규모의 대형 폭발 아스키 아트
        const string art = @"
     \   |   /
      .- * -.
    -- * BOOM * --
      '- * -'
     /   |   \
   .   .   .   .";
        return new Shape(art, ' ');
    }
}
