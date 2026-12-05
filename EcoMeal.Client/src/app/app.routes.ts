import { Routes } from '@angular/router';
import { Businesses } from '../Pages/businesses/businesses';
import { PackagesPage } from '../Pages/packages/packages';
import { LoginComponent } from '../Components/login/login';
import { AuthGuard } from '../Services/auth-guard';
import { PackageDetailsPage } from '../Pages/package-details/package-details';
import { BusinessDetailsPage } from '../Pages/business-details/business-details';

export const routes: Routes = [
    {
        path: '',
        redirectTo: 'business',
        pathMatch: 'full'
    },
    {
        path: 'business',
        component: Businesses
    },
    {
        path: 'packages',
        component: PackagesPage
    },
    {
        path: 'login',
        component: LoginComponent
    },
    {
        path: 'profile',
        canActivate: [AuthGuard],
        loadComponent: () =>
        import('../Components/profile/profile').then((m) => m.ProfileComponent),
    },
    {
    path: 'packages/:id',
    component: PackageDetailsPage
    },
    {
    path: 'business/:id',
    component: BusinessDetailsPage
},
    {
        path: '**',
        redirectTo: 'business'
    }
];