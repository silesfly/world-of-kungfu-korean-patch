using System.Collections.Generic;

namespace WorldOfKungfuKoreanPatch
{
    // The trait scroll draws one Han character taken from the Chinese trait name
    // (TraitIconController.InitTraitIcon -> b06Row.name[0]). The generic translation
    // table would turn that character into a word ("无" -> 없음), mix scripts inside
    // one nine-grid, and clip in the single-character box. This table maps every
    // glyph the trait table can produce to one Korean Han reading, so the grid reads
    // 호·무·일·호 everywhere. Readings follow the Korean trait name where the name
    // spells that character out (325 of 332); the rest take the dictionary reading
    // because the Korean name translates the word instead of reading it.
    internal static class TraitGlyphMap
    {
        private static readonly Dictionary<char, char> ByGlyph = new Dictionary<char, char>
        {
            { '天', '천' }, // 17 traits, e.g. 天山剑阵
            { '心', '심' }, // 16 traits, e.g. 心无杂念
            { '大', '대' }, // 14 traits, e.g. 大理血脉
            { '一', '일' }, // 11 traits, e.g. 一闻千悟
            { '六', '육' }, // 10 traits, e.g. 六根指
            { '佛', '불' }, // 8 traits, e.g. 佛心佛像
            { '破', '파' }, // 8 traits, e.g. 破庙大侠
            { '断', '단' }, // 7 traits, e.g. 断臂
            { '百', '백' }, // 7 traits, e.g. 百毒不侵
            { '震', '진' }, // 7 traits, e.g. 震荆襄
            { '不', '불' }, // 6 traits, e.g. 不离杯
            { '无', '무' }, // 6 traits, e.g. 无怨无悔我走我路
            { '羽', '우' }, // 6 traits, e.g. 羽衣门主
            { '三', '삼' }, // 5 traits, e.g. 三因指诀
            { '东', '동' }, // 5 traits, e.g. 东海圣婴
            { '五', '오' }, // 5 traits, e.g. 五音不全
            { '仙', '선' }, // 5 traits, e.g. 仙根入骨
            { '剑', '검' }, // 5 traits, e.g. 剑神后裔
            { '北', '북' }, // 5 traits, e.g. 北地游侠
            { '回', '회' }, // 5 traits, e.g. 回鹘血脉
            { '太', '태' }, // 5 traits, e.g. 太湖少侠
            { '明', '명' }, // 5 traits, e.g. 明月照大江
            { '江', '강' }, // 5 traits, e.g. 江南扶风式
            { '洞', '동' }, // 5 traits, e.g. 洞庭少侠
            { '潇', '소' }, // 5 traits, e.g. 潇湘夜雨式
            { '神', '신' }, // 5 traits, e.g. 神锋无影咒
            { '自', '자' }, // 5 traits, e.g. 自闭症
            { '青', '청' }, // 5 traits, e.g. 青城少侠
            { '七', '칠' }, // 4 traits, e.g. 七星剑意
            { '云', '운' }, // 4 traits, e.g. 云州断门式
            { '先', '선' }, // 4 traits, e.g. 先秦剑意
            { '凝', '응' }, // 4 traits, e.g. 凝思调息
            { '千', '천' }, // 4 traits, e.g. 千杯不醉
            { '小', '소' }, // 4 traits, e.g. 小有善根
            { '左', '좌' }, // 4 traits, e.g. 左撇子
            { '武', '무' }, // 4 traits, e.g. 武学奇才
            { '白', '백' }, // 4 traits, e.g. 白鹿游龙
            { '童', '동' }, // 4 traits, e.g. 童子身
            { '虎', '호' }, // 4 traits, e.g. 虎虎生威
            { '身', '신' }, // 4 traits, e.g. 身法飘逸
            { '酒', '주' }, // 4 traits, e.g. 酒里乾坤
            { '醉', '취' }, // 4 traits, e.g. 醉玉颓山
            { '飞', '비' }, // 4 traits, e.g. 飞贼后裔
            { '中', '중' }, // 3 traits, e.g. 中冲指力
            { '九', '구' }, // 3 traits, e.g. 九打十八破
            { '二', '이' }, // 3 traits, e.g. 二十三丝动紫皇
            { '傻', '사' }, // 3 traits, e.g. 傻人傻福
            { '南', '남' }, // 3 traits, e.g. 南侠
            { '参', '참' }, // 3 traits, e.g. 参横斗转式
            { '君', '군' }, // 3 traits, e.g. 君子慎独
            { '嗜', '기' }, // 3 traits, e.g. 嗜血狂暴
            { '四', '사' }, // 3 traits, e.g. 四相劈空
            { '如', '여' }, // 3 traits, e.g. 如松之劲
            { '家', '가' }, // 3 traits, e.g. 家风淳朴
            { '拈', '염' }, // 3 traits, e.g. 拈花指诀
            { '游', '유' }, // 3 traits, e.g. 游狐藏身
            { '烟', '연' }, // 3 traits, e.g. 烟锁寒江十里堤
            { '玄', '현' }, // 3 traits, e.g. 玄牝之力
            { '玲', '영' }, // 3 traits, e.g. 玲珑指
            { '石', '석' }, // 3 traits, e.g. 石肤避火
            { '移', '이' }, // 3 traits, e.g. 移穴通脉
            { '西', '서' }, // 3 traits, e.g. 西域圣子
            { '连', '연' }, // 3 traits, e.g. 连身棍
            { '通', '통' }, // 3 traits, e.g. 通关手
            { '道', '도' }, // 3 traits, e.g. 道家根基
            { '阴', '음' }, // 3 traits, e.g. 阴阳眼
            { '黑', '흑' }, // 3 traits, e.g. 黑面如来
            { '万', '만' }, // 2 traits, e.g. 万蛊噬骨
            { '义', '의' }, // 2 traits, e.g. 义军后裔
            { '乱', '난' }, // 2 traits, e.g. 乱云狂卷回旋疾
            { '以', '이' }, // 2 traits, e.g. 以客犯主式
            { '伤', '상' }, // 2 traits, e.g. 伤筋断脉
            { '体', '체' }, // 2 traits, e.g. 体态轻盈
            { '侠', '협' }, // 2 traits, e.g. 侠之大者
            { '儒', '유' }, // 2 traits, e.g. 儒家根基
            { '八', '팔' }, // 2 traits, e.g. 八音迭奏
            { '兰', '난' }, // 2 traits, e.g. 兰芷清心
            { '养', '양' }, // 2 traits, e.g. 养吾永志意如山
            { '内', '내' }, // 2 traits, e.g. 内劲避火
            { '冷', '냉' }, // 2 traits, e.g. 冷面书生
            { '匿', '닉' }, // 2 traits, e.g. 匿影藏形
            { '十', '십' }, // 2 traits, e.g. 十寒八火功
            { '华', '화' }, // 2 traits, e.g. 华夏血脉
            { '圣', '성' }, // 2 traits, e.g. 圣贤后裔
            { '寂', '적' }, // 2 traits, e.g. 寂影飞星
            { '巴', '파' }, // 2 traits, e.g. 巴蜀大侠
            { '强', '강' }, // 2 traits, e.g. 强迫症
            { '归', '귀' }, // 2 traits, e.g. 归元秘劲
            { '御', '어' }, // 2 traits, e.g. 御神剑式
            { '忍', '인' }, // 2 traits, e.g. 忍辱偷生
            { '忠', '충' }, // 2 traits, e.g. 忠义两全
            { '性', '성' }, // 2 traits, e.g. 性格孤僻
            { '招', '초' }, // 2 traits, e.g. 招猫递狗
            { '掌', '장' }, // 2 traits, e.g. 掌门之志
            { '摩', '마' }, // 2 traits, e.g. 摩诃迦叶指诀
            { '暗', '암' }, // 2 traits, e.g. 暗影客
            { '来', '내' }, // 2 traits, e.g. 来去如风
            { '柔', '유' }, // 2 traits, e.g. 柔身法
            { '毒', '독' }, // 2 traits, e.g. 毒虫化气功
            { '气', '기' }, // 2 traits, e.g. 气力充盈
            { '洁', '결' }, // 2 traits, e.g. 洁癖
            { '浑', '혼' }, // 2 traits, e.g. 浑行阴阳
            { '清', '청' }, // 2 traits, e.g. 清音长啸
            { '湘', '상' }, // 2 traits, e.g. 湘西匪首
            { '狗', '구' }, // 2 traits, e.g. 狗屎运
            { '独', '독' }, // 2 traits, e.g. 独眼
            { '瘸', '각' }, // 2 traits, e.g. 瘸腿
            { '福', '복' }, // 2 traits, e.g. 福薄命浅
            { '离', '이' }, // 2 traits, e.g. 离经藏道
            { '粗', '조' }, // 2 traits, e.g. 粗枝大叶
            { '精', '정' }, // 2 traits, e.g. 精打细算
            { '纯', '순' }, // 2 traits, e.g. 纯阳体质
            { '经', '경' }, // 2 traits, e.g. 经脉逆转
            { '缠', '전' }, // 2 traits, e.g. 缠字诀
            { '罪', '죄' }, // 2 traits, e.g. 罪天罚地
            { '花', '화' }, // 2 traits, e.g. 花间弄蝶式
            { '荒', '황' }, // 2 traits, e.g. 荒村野尼
            { '血', '혈' }, // 2 traits, e.g. 血魔功
            { '衡', '형' }, // 2 traits, e.g. 衡山门人
            { '赛', '새' }, // 2 traits, e.g. 赛伯牙
            { '邪', '사' }, // 2 traits, e.g. 邪门根基
            { '采', '채' }, // 2 traits, e.g. 采花贼
            { '野', '야' }, // 2 traits, e.g. 野刀客
            { '金', '금' }, // 2 traits, e.g. 金刚不坏体
            { '铁', '철' }, // 2 traits, e.g. 铁砂掌力
            { '镖', '표' }, // 2 traits, e.g. 镖师后裔
            { '雨', '우' }, // 2 traits, e.g. 雨打飞花式
            { '雪', '설' }, // 2 traits, e.g. 雪里滚刀
            { '顽', '완' }, // 2 traits, e.g. 顽童心智
            { '风', '풍' }, // 2 traits, e.g. 风里藏刀
            { '鬼', '귀' }, // 2 traits, e.g. 鬼目蜥蜴眼
            { '丐', '개' }, // 1 traits, e.g. 丐祖传人
            { '两', '양' }, // 1 traits, e.g. 两仪化四象之力
            { '丹', '단' }, // 1 traits, e.g. 丹田阳池运关冲
            { '事', '사' }, // 1 traits, e.g. 事了拂衣水向东
            { '井', '정' }, // 1 traits, e.g. 井切法
            { '亢', '항' }, // 1 traits, e.g. 亢龙有悔
            { '人', '인' }, // 1 traits, e.g. 人在江湖潇洒自如
            { '倒', '도' }, // 1 traits, e.g. 倒乱阴阳式
            { '傀', '괴' }, // 1 traits, e.g. 傀俄而卧玉山崩
            { '催', '최' }, // 1 traits, e.g. 催敌首脑
            { '傲', '오' }, // 1 traits, e.g. 傲气面对千重浪
            { '克', '극' }, // 1 traits, e.g. 克己
            { '党', '당' }, // 1 traits, e.g. 党项血脉
            { '全', '전' }, // 1 traits, e.g. 全真道人
            { '兵', '병' }, // 1 traits, e.g. 兵者诡道侵火风
            { '凄', '처' }, // 1 traits, e.g. 凄风悲秋
            { '凌', '능' }, // 1 traits, e.g. 凌虚三指
            { '凡', '범' }, // 1 traits, e.g. 凡圣同归
            { '出', '출' }, // 1 traits, e.g. 出手式
            { '刀', '도' }, // 1 traits, e.g. 刀狂
            { '削', '삭' }, // 1 traits, e.g. 削筋断骨逆转阴阳
            { '动', '동' }, // 1 traits, e.g. 动若参商
            { '劫', '겁' }, // 1 traits, e.g. 劫阳炽炎式
            { '包', '포' }, // 1 traits, e.g. 包罗万象
            { '化', '화' }, // 1 traits, e.g. 化功体质
            { '半', '반' }, // 1 traits, e.g. 半月冲霄疯魔式
            { '双', '쌍' }, // 1 traits, e.g. 双目失明
            { '变', '변' }, // 1 traits, e.g. 变应玑衡
            { '口', '구' }, // 1 traits, e.g. 口吞尚方宝剑
            { '同', '동' }, // 1 traits, e.g. 同气连枝
            { '名', '명' }, // 1 traits, e.g. 名门之后
            { '吐', '토' }, // 1 traits, e.g. 吐蕃血脉
            { '吸', '흡' }, // 1 traits, e.g. 吸星体质
            { '周', '주' }, // 1 traits, e.g. 周身带风
            { '哑', '아' }, // 1 traits, e.g. 哑
            { '唯', '유' }, // 1 traits, e.g. 唯吾独尊功
            { '啮', '설' }, // 1 traits, e.g. 啮血沁骨
            { '喜', '희' }, // 1 traits, e.g. 喜怒无常
            { '嘉', '가' }, // 1 traits, e.g. 嘉兴俊杰
            { '地', '지' }, // 1 traits, e.g. 地狱莲华
            { '坚', '견' }, // 1 traits, e.g. 坚壁阵之祖
            { '多', '다' }, // 1 traits, e.g. 多重人格
            { '夜', '야' }, // 1 traits, e.g. 夜灯勤礼塔中仙
            { '失', '실' }, // 1 traits, e.g. 失聪
            { '夹', '협' }, // 1 traits, e.g. 夹枪带棍
            { '夺', '탈' }, // 1 traits, e.g. 夺命连环
            { '奇', '기' }, // 1 traits, e.g. 奇兵八阵深谙地形
            { '契', '계' }, // 1 traits, e.g. 契丹血脉
            { '女', '여' }, // 1 traits, e.g. 女真血脉
            { '好', '호' }, // 1 traits, e.g. 好主人
            { '妙', '묘' }, // 1 traits, e.g. 妙音
            { '姑', '고' }, // 1 traits, e.g. 姑子素心
            { '孔', '공' }, // 1 traits, e.g. 孔武有力
            { '孤', '고' }, // 1 traits, e.g. 孤星迥泛
            { '定', '정' }, // 1 traits, e.g. 定珠降魔
            { '少', '소' }, // 1 traits, e.g. 少年成名
            { '尽', '진' }, // 1 traits, e.g. 尽灭暗道
            { '山', '산' }, // 1 traits, e.g. 山泽变风雷
            { '岳', '악' }, // 1 traits, e.g. 岳王传世回马一枪
            { '巧', '교' }, // 1 traits, e.g. 巧簧如丝
            { '希', '희' }, // 1 traits, e.g. 希夷永志无绝期
            { '带', '대' }, // 1 traits, e.g. 带头大哥
            { '幽', '유' }, // 1 traits, e.g. 幽冥之疫
            { '庄', '장' }, // 1 traits, e.g. 庄里通吃
            { '庖', '포' }, // 1 traits, e.g. 庖丁再世
            { '开', '개' }, // 1 traits, e.g. 开阳增一
            { '弹', '탄' }, // 1 traits, e.g. 弹指神通
            { '影', '영' }, // 1 traits, e.g. 影若银貂
            { '急', '급' }, // 1 traits, e.g. 急奏转飞蓬
            { '恶', '악' }, // 1 traits, e.g. 恶贯满盈
            { '惊', '경' }, // 1 traits, e.g. 惊奇骨
            { '想', '상' }, // 1 traits, e.g. 想学啊你我教你啊
            { '扑', '박' }, // 1 traits, e.g. 扑天雕
            { '扶', '부' }, // 1 traits, e.g. 扶摇九霄步
            { '抑', '울' }, // 1 traits, e.g. 抑郁症
            { '抚', '무' }, // 1 traits, e.g. 抚穴指诀
            { '抠', '구' }, // 1 traits, e.g. 抠鼻挖眼
            { '拳', '권' }, // 1 traits, e.g. 拳神
            { '捉', '착' }, // 1 traits, e.g. 捉坎填离踏雾冲虚
            { '损', '손' }, // 1 traits, e.g. 损则有孚
            { '换', '환' }, // 1 traits, e.g. 换日偷天
            { '撒', '살' }, // 1 traits, e.g. 撒星破万钧
            { '擒', '금' }, // 1 traits, e.g. 擒龙法
            { '攻', '공' }, // 1 traits, e.g. 攻不破摔不烂
            { '料', '요' }, // 1 traits, e.g. 料敌机先
            { '新', '신' }, // 1 traits, e.g. 新生钢印
            { '日', '일' }, // 1 traits, e.g. 日月同辉
            { '星', '성' }, // 1 traits, e.g. 星宿逆旋
            { '暮', '모' }, // 1 traits, e.g. 暮暮朝朝式
            { '曼', '만' }, // 1 traits, e.g. 曼荼罗
            { '月', '월' }, // 1 traits, e.g. 月落潮生
            { '木', '목' }, // 1 traits, e.g. 木剌夷
            { '未', '미' }, // 1 traits, e.g. 未风凌尘劲
            { '朱', '주' }, // 1 traits, e.g. 朱絃疏越有遗音
            { '根', '근' }, // 1 traits, e.g. 根基纯正
            { '棍', '곤' }, // 1 traits, e.g. 棍佛
            { '污', '오' }, // 1 traits, e.g. 污血毒肠
            { '没', '몰' }, // 1 traits, e.g. 没轻没重
            { '法', '법' }, // 1 traits, e.g. 法身金刚
            { '波', '파' }, // 1 traits, e.g. 波斯血脉
            { '浪', '낭' }, // 1 traits, e.g. 浪剑客
            { '浮', '부' }, // 1 traits, e.g. 浮尘游身式
            { '深', '심' }, // 1 traits, e.g. 深谋远虑
            { '渡', '도' }, // 1 traits, e.g. 渡头残血
            { '漫', '만' }, // 1 traits, e.g. 漫天花雨式
            { '濒', '빈' }, // 1 traits, e.g. 濒临死亡
            { '瀑', '폭' }, // 1 traits, e.g. 瀑雨梨花劲
            { '火', '화' }, // 1 traits, e.g. 火肤鳞皮
            { '灰', '회' }, // 1 traits, e.g. 灰容土貌
            { '炎', '염' }, // 1 traits, e.g. 炎炎祛厄定珠降魔
            { '照', '조' }, // 1 traits, e.g. 照后脖颈子一斩
            { '熊', '웅' }, // 1 traits, e.g. 熊熊烈火之志
            { '熬', '오' }, // 1 traits, e.g. 熬鹰眼
            { '燃', '연' }, // 1 traits, e.g. 燃火碧烟式
            { '爆', '폭' }, // 1 traits, e.g. 爆炸艺术
            { '犽', '아' }, // 1 traits, e.g. 犽月流空斩
            { '狂', '광' }, // 1 traits, e.g. 狂风弄潮劲
            { '玩', '완' }, // 1 traits, e.g. 玩火体质
            { '琅', '낭' }, // 1 traits, e.g. 琅环阁门人
            { '琼', '경' }, // 1 traits, e.g. 琼皮脂血
            { '登', '등' }, // 1 traits, e.g. 登云踏雾劲
            { '皮', '피' }, // 1 traits, e.g. 皮糙肉厚
            { '相', '상' }, // 1 traits, e.g. 相貌丑陋
            { '眉', '미' }, // 1 traits, e.g. 眉清目秀
            { '真', '진' }, // 1 traits, e.g. 真气护体
            { '知', '지' }, // 1 traits, e.g. 知行合一
            { '硝', '초' }, // 1 traits, e.g. 硝石大师
            { '硫', '유' }, // 1 traits, e.g. 硫磺原是火中精
            { '碎', '쇄' }, // 1 traits, e.g. 碎宇灭世
            { '碧', '벽' }, // 1 traits, e.g. 碧火玄冰功
            { '礼', '례' }, // 1 traits, e.g. 礼敬如来
            { '禁', '금' }, // 1 traits, e.g. 禁军教头
            { '穴', '혈' }, // 1 traits, e.g. 穴脉异体
            { '空', '공' }, // 1 traits, e.g. 空空奇迹
            { '突', '돌' }, // 1 traits, e.g. 突厥血脉
            { '笑', '소' }, // 1 traits, e.g. 笑红尘
            { '筋', '근' }, // 1 traits, e.g. 筋脉逆转
            { '素', '소' }, // 1 traits, e.g. 素琴挽风
            { '紧', '긴' }, // 1 traits, e.g. 紧气提子
            { '练', '연' }, // 1 traits, e.g. 练武奇才
            { '绵', '면' }, // 1 traits, e.g. 绵绵存续功
            { '缓', '완' }, // 1 traits, e.g. 缓缓续真功
            { '罗', '나' }, // 1 traits, e.g. 罗汉转世
            { '老', '노' }, // 1 traits, e.g. 老祖暗护
            { '肩', '견' }, // 1 traits, e.g. 肩硬头铁
            { '胠', '거' }, // 1 traits, e.g. 胠箧之道
            { '能', '능' }, // 1 traits, e.g. 能工巧匠
            { '舞', '무' }, // 1 traits, e.g. 舞风踏破千层浪
            { '苦', '고' }, // 1 traits, e.g. 苦守寒窑
            { '英', '영' }, // 1 traits, e.g. 英雄后裔
            { '荡', '탕' }, // 1 traits, e.g. 荡气涤尘
            { '荤', '훈' }, // 1 traits, e.g. 荤腥体质
            { '药', '약' }, // 1 traits, e.g. 药王酒劲
            { '莫', '막' }, // 1 traits, e.g. 莫言心事与谁知
            { '落', '낙' }, // 1 traits, e.g. 落齿断发功
            { '蒙', '몽' }, // 1 traits, e.g. 蒙古血脉
            { '虚', '허' }, // 1 traits, e.g. 虚实滑涩脉
            { '蛇', '사' }, // 1 traits, e.g. 蛇鹤八步
            { '融', '융' }, // 1 traits, e.g. 融合贯通
            { '行', '행' }, // 1 traits, e.g. 行必有正
            { '襄', '양' }, // 1 traits, e.g. 襄阳少侠
            { '覆', '복' }, // 1 traits, e.g. 覆海绝云劲
            { '见', '견' }, // 1 traits, e.g. 见龙在渊飞龙在天
            { '触', '촉' }, // 1 traits, e.g. 触类旁通
            { '诸', '제' }, // 1 traits, e.g. 诸法实相
            { '调', '조' }, // 1 traits, e.g. 调阴理阳功
            { '豪', '호' }, // 1 traits, e.g. 豪侠后裔
            { '走', '주' }, // 1 traits, e.g. 走路无声
            { '超', '초' }, // 1 traits, e.g. 超凡脱俗
            { '躁', '조' }, // 1 traits, e.g. 躁郁症
            { '轮', '윤' }, // 1 traits, e.g. 轮回钢印
            { '过', '과' }, // 1 traits, e.g. 过目不忘
            { '运', '운' }, // 1 traits, e.g. 运筹帷幄
            { '进', '진' }, // 1 traits, e.g. 进退有道
            { '追', '추' }, // 1 traits, e.g. 追风劲
            { '逆', '역' }, // 1 traits, e.g. 逆运真气掌凝冰
            { '逍', '소' }, // 1 traits, e.g. 逍遥气决
            { '透', '투' }, // 1 traits, e.g. 透骨打穴法
            { '避', '피' }, // 1 traits, e.g. 避毒有术
            { '郁', '욱' }, // 1 traits, e.g. 郁郁寡欢
            { '重', '중' }, // 1 traits, e.g. 重器无形大希天成
            { '钢', '강' }, // 1 traits, e.g. 钢筋铁骨
            { '钻', '천' }, // 1 traits, e.g. 钻心指力
            { '铨', '전' }, // 1 traits, e.g. 铨德钧物
            { '长', '장' }, // 1 traits, e.g. 长舟摆渡君子御风
            { '闭', '폐' }, // 1 traits, e.g. 闭弹挑剔式
            { '问', '문' }, // 1 traits, e.g. 问题儿童
            { '闹', '요' }, // 1 traits, e.g. 闹市隐侠
            { '阎', '염' }, // 1 traits, e.g. 阎王敌
            { '陌', '맥' }, // 1 traits, e.g. 陌上晚烟
            { '雁', '안' }, // 1 traits, e.g. 雁阵惊寒
            { '霸', '패' }, // 1 traits, e.g. 霸王刀法
            { '面', '면' }, // 1 traits, e.g. 面相凶狠
            { '音', '음' }, // 1 traits, e.g. 音痴
            { '顾', '고' }, // 1 traits, e.g. 顾应法
            { '骨', '골' }, // 1 traits, e.g. 骨骼惊奇
            { '高', '고' }, // 1 traits, e.g. 高山流水觅知音
            { '鹰', '응' }, // 1 traits, e.g. 鹰视狼顾
            { '麒', '기' }, // 1 traits, e.g. 麒麟三十六步
            { '龙', '용' }, // 1 traits, e.g. 龙象般若十八泥犁
            { '龟', '귀' }, // 1 traits, e.g. 龟息术
        };

        internal static int Count { get { return ByGlyph.Count; } }

        /// <summary>Reading for a trait glyph, or '\0' when the table has none.</summary>
        internal static char Reading(char glyph)
        {
            char reading;
            return ByGlyph.TryGetValue(glyph, out reading) ? reading : '\0';
        }

        /// <summary>Display string for a Chinese trait name, or null to leave the text alone.</summary>
        internal static string ReadingOf(string chineseName)
        {
            if (string.IsNullOrEmpty(chineseName)) return null;
            char reading = Reading(chineseName[0]);
            if (reading == '\0') return null;
            return reading.ToString();
        }
    }
}
