import SYSTEM from '@/app/consts/system';
import { MetadataRoute } from 'next';

export default function sitemap(): MetadataRoute.Sitemap {
    const baseUrl = SYSTEM.URL_BASE;

    return [
        {
            url: `${baseUrl}/orquestra`,
            lastModified: new Date(),
            changeFrequency: 'weekly',
            priority: 1.0
        },
        {
            url: `${baseUrl}/ajuda`,
            lastModified: new Date(),
            changeFrequency: 'monthly',
            priority: 0.5
        }
    ];
}
